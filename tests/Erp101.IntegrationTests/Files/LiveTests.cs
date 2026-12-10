using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Channels;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Files.PicturesApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 09 §8 scenarios 5 and 6: the live hub tells connected clients which records changed (L1–L6).</summary>
[Collection(ApiCollection.Name)]
public sealed class LiveTests(ApiFactory factory)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task S1_a_saved_record_reaches_a_client_that_may_see_it_L2_L3()
    {
        using var admin = await factory.AdminClientAsync();
        await using var live = await ConnectAsync(admin);

        var (supplier, _, _) = await SupplierAsync(admin);

        var change = await live.WaitForAsync(m => m.Entity == "supplier" && m.Id == supplier && m.Action == "created");
        Assert.Equal("procurement", change.Topic);
        await SupplierAsync(admin); // more changes keep coming
        Assert.NotNull(await live.WaitForAsync(m => m.Entity == "supplier" && m.Action == "created" && m.Id != supplier));
    }

    [Fact]
    public async Task S2_a_client_hears_only_about_the_areas_its_permissions_allow_L3_L5()
    {
        using var admin = await factory.AdminClientAsync();
        using var stock = await PersonAsync(factory, admin, Permissions.InventoryView);
        await using var live = await ConnectAsync(stock.Client);

        await SupplierAsync(admin); // procurement: not for this person
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1)); // inventory: for this person

        var heard = await live.WaitForAsync(m => m.Entity == "material" && m.Id == card);
        Assert.Equal("inventory", heard.Topic);
        Assert.Equal(JsonValueKind.String, heard.Raw.GetProperty("action").ValueKind);
        Assert.DoesNotContain(live.Seen, m => m.Entity == "supplier");
        Assert.DoesNotContain(live.Seen, m => m.Raw.EnumerateObject().Any(p => p.Name is not ("topic" or "entity" or "id" or "action"))); // ids only, no data
    }

    [Fact]
    public async Task S3_a_tasks_chat_and_files_reach_its_two_people_L4()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var stranger = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var manager = await PersonAsync(factory, admin, Permissions.TasksManage);
        await using var workerLive = await ConnectAsync(worker.Client);
        await using var strangerLive = await ConnectAsync(stranger.Client);
        await using var managerLive = await ConnectAsync(manager.Client);

        var task = await CreateAsync(manager.Client, CustomBody(worker.Id, worker.DepartmentId));
        Assert.NotNull(await workerLive.WaitForAsync(m => m.Entity == "task" && m.Id == task.Id && m.Action == "created"));
        Assert.NotNull(await managerLive.WaitForAsync(m => m.Entity == "task" && m.Id == task.Id));

        Assert.Equal(System.Net.HttpStatusCode.Created, (await task.PostMessageAsync(manager.Client, "مرحبا")).StatusCode);
        Assert.NotNull(await workerLive.WaitForAsync(m => m.Entity == "task-message"));

        var (file, _, _) = await UploadedAsync(worker.Client, "task", task.Id, "نتيجة.pdf");
        Assert.NotNull(await workerLive.WaitForAsync(m => m.Entity == "attachment" && m.Id == file));
        Assert.NotNull(await managerLive.WaitForAsync(m => m.Entity == "attachment" && m.Id == file));

        // The other employee has nothing to do with this task.
        await Task.Delay(1500);
        Assert.DoesNotContain(strangerLive.Seen, m => m.Entity is "task" or "task-message" or "attachment");
    }

    [Fact]
    public async Task S4_deleting_tells_clients_too()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, etag, _) = await SupplierAsync(admin);
        await using var live = await ConnectAsync(admin);

        Assert.Equal(System.Net.HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/suppliers/{supplier}", etag)).StatusCode);

        Assert.NotNull(await live.WaitForAsync(m => m.Entity == "supplier" && m.Id == supplier && m.Action == "deleted"));
    }

    [Fact]
    public async Task S6_changing_a_components_picture_tells_clients_the_node_changed_spec_10()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);
        await using var live = await ConnectAsync(admin);

        var put = await PutImageAsync(admin, node, etag);
        var change = await live.WaitForAsync(m => m.Entity == "bom-node" && m.Id == node && m.Action == "updated");
        Assert.Equal("projects", change.Topic);

        Assert.Equal(System.Net.HttpStatusCode.OK, (await DeleteImageAsync(admin, node, put.Headers.ETag)).StatusCode);
        Assert.NotNull(await live.WaitForAsync(m => m.Entity == "bom-node" && m.Id == node && m.Action == "updated"));
    }


    [Fact]
    public async Task S8_folder_changes_are_sent_with_ids_only_spec_18_D9()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        await using var live = await ConnectAsync(admin);

        var (folder, etag) = await FoldersApi.FolderAsync(admin, node, "حي");

        var created = await live.WaitForAsync(m => m.Entity == "folder" && m.Id == folder && m.Action == "created");
        Assert.Equal("projects", created.Topic);
        Assert.Equal(System.Net.HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/folders/{folder}", etag)).StatusCode);
        Assert.NotNull(await live.WaitForAsync(m => m.Entity == "folder" && m.Id == folder && m.Action == "deleted"));
    }
    [Fact]
    public async Task S7_models_and_catalog_lists_tell_clients_too()
    {
        using var admin = await factory.AdminClientAsync();
        var (project, _, _, _) = await CreateProjectAsync(admin);
        await using var live = await ConnectAsync(admin);

        var model = await admin.PostAsJsonAsync(U($"/api/v1/projects/{project}/models"), new { name = "موديل حي", description = string.Empty });
        Assert.Equal(System.Net.HttpStatusCode.Created, model.StatusCode);
        var modelId = (await model.JsonAsync()).GetProperty("id").GetGuid();
        Assert.NotNull(await live.WaitForAsync(m => m.Entity == "project-model" && m.Id == modelId && m.Action == "created"));

        var option = await admin.PostAsJsonAsync(U("/api/v1/catalog-options"), new { list = "category", name = $"فئة حية {Guid.NewGuid():N}", code = $"L{Random.Shared.Next(100, 999)}" });
        Assert.Equal(System.Net.HttpStatusCode.Created, option.StatusCode);
        var optionId = (await option.JsonAsync()).GetProperty("id").GetGuid();
        Assert.NotNull(await live.WaitForAsync(m => m.Entity == "catalog-option" && m.Id == optionId && m.Action == "created"));
    }

    [Fact]
    public async Task S5_a_connection_without_a_valid_token_is_refused_L1()
    {
        var anonymous = new HubConnectionBuilder().WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/live"), Options(null)).Build();
        var forged = new HubConnectionBuilder().WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/live"), Options("not-a-token")).Build();

        await Assert.ThrowsAnyAsync<Exception>(() => anonymous.StartAsync());
        await Assert.ThrowsAnyAsync<Exception>(() => forged.StartAsync());
        await anonymous.DisposeAsync();
        await forged.DisposeAsync();
    }

    private Action<HttpConnectionOptions> Options(string? token) => options =>
    {
        options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
        options.Transports = HttpTransportType.LongPolling;
        options.AccessTokenProvider = () => Task.FromResult(token);
    };

    private async Task<LiveClient> ConnectAsync(HttpClient signedIn)
    {
        var token = signedIn.DefaultRequestHeaders.Authorization!.Parameter!;
        var connection = new HubConnectionBuilder().WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/live"), Options(token)).Build();
        var client = new LiveClient(connection);
        await connection.StartAsync();
        await Task.Delay(1000); // the first client of a process makes the Redis backplane subscribe; changes made before that are not delivered
        return client;
    }

    /// <summary>A connected client collecting what the hub sends it.</summary>
    private sealed class LiveClient : IAsyncDisposable
    {
        private readonly HubConnection _connection;
        private readonly Channel<Message> _channel = Channel.CreateUnbounded<Message>();
        private readonly List<Message> _seen = [];

        public LiveClient(HubConnection connection)
        {
            _connection = connection;
            connection.On<JsonElement>("changed", raw =>
            {
                var clone = raw.Clone();
                var message = new Message(
                    clone.GetProperty("topic").GetString()!, clone.GetProperty("entity").GetString()!, clone.GetProperty("id").GetGuid(), clone.GetProperty("action").GetString()!, clone);
                lock (_seen)
                {
                    _seen.Add(message);
                }

                _channel.Writer.TryWrite(message);
            });
        }

        public IReadOnlyList<Message> Seen
        {
            get
            {
                lock (_seen)
                {
                    return [.. _seen];
                }
            }
        }

        /// <summary>The first message matching, waiting up to <see cref="Patience"/>; fails the test when none comes.</summary>
        public async Task<Message> WaitForAsync(Func<Message, bool> match)
        {
            using var timeout = new CancellationTokenSource(Patience);
            try
            {
                await foreach (var message in _channel.Reader.ReadAllAsync(timeout.Token))
                {
                    if (match(message))
                    {
                        return message;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // fall through to the failure below
            }

            Assert.Fail($"No matching live message within {Patience.TotalSeconds}s. Received: {string.Join(", ", Seen.Select(m => $"{m.Entity}/{m.Action}"))}");
            return null!;
        }

        public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
    }

    private sealed record Message(string Topic, string Entity, Guid Id, string Action, JsonElement Raw);
}
