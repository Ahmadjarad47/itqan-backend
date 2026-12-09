using Erp101.Domain.Bom;

namespace Erp101.Domain.UnitTests.Bom;

/// <summary>Rules C6 and C10 to C12 of docs/modules/13-bom-configurations.md.</summary>
public sealed class ConfigurationTests
{
    private static readonly Guid Project = Guid.CreateVersion7();

    private static BomNode Node(string code, InfluenceRole role, NodeVariability variability = NodeVariability.Variable)
    {
        var root = BomNode.CreateRoot(Project, "ROOT", "root", "", Discipline.Mechanical);
        var node = BomNode.CreateChild(root, code, code, "", Discipline.Mechanical, null, 1, UnitOfMeasure.Pcs);
        node.Classify(variability, [VariabilityCriterion.Development], "", role);
        return node;
    }

    private static NodeVersion Version(BomNode node, int number, bool retired = false)
    {
        var version = NodeVersion.Create(node.Id, number, "", null);
        if (retired)
        {
            version.Retire();
        }

        return version;
    }

    private static NodeImpact Impact(BomNode influencer, BomNode affected) => NodeImpact.Create(Project, influencer.Id, affected.Id, "يؤثر");

    // ----- coverage (C6)

    [Fact]
    public void Every_active_version_on_each_side_needs_a_partner_C6()
    {
        var a1 = Guid.CreateVersion7();
        var a2 = Guid.CreateVersion7();
        var b1 = Guid.CreateVersion7();
        var b2 = Guid.CreateVersion7();

        var (noInfluencer, noAffected) = CompatibilityCoverage.Uncovered([a1, a2], [b1, b2], [(a1, b1)]);

        Assert.Equal([a2], noInfluencer);
        Assert.Equal([b2], noAffected);
    }

    [Fact]
    public void Links_to_versions_that_are_no_longer_active_do_not_count_C6()
    {
        var a1 = Guid.CreateVersion7();
        var b1 = Guid.CreateVersion7();
        var retired = Guid.CreateVersion7();

        var (noInfluencer, noAffected) = CompatibilityCoverage.Uncovered([a1], [b1], [(a1, retired)]);

        Assert.Equal([a1], noInfluencer);
        Assert.Equal([b1], noAffected);
    }

    // ----- resolution (C10 to C12)

    [Fact]
    public void A_variable_node_with_no_influencer_is_chosen_by_the_user_and_the_affected_one_waits_C11()
    {
        var camera = Node("CAM", InfluenceRole.Influencer);
        var mount = Node("MNT", InfluenceRole.Affected);
        NodeVersion[] cameraVersions = [Version(camera, 1), Version(camera, 2)];
        NodeVersion[] mountVersions = [Version(mount, 1), Version(mount, 2)];

        var result = ConfigurationResolver.Resolve(
            [camera, mount],
            [.. cameraVersions, .. mountVersions],
            [Impact(camera, mount)],
            [(cameraVersions[0].Id, mountVersions[0].Id), (cameraVersions[1].Id, mountVersions[1].Id)],
            new Dictionary<Guid, Guid>());

        Assert.Equal(ResolutionStatus.Choose, result.Components.Single(c => c.NodeId == camera.Id).Status);
        Assert.Equal(ResolutionStatus.Waiting, result.Components.Single(c => c.NodeId == mount.Id).Status);
        Assert.False(result.Complete);
    }

    [Fact]
    public void One_fitting_version_is_taken_by_the_system_C11()
    {
        var camera = Node("CAM", InfluenceRole.Influencer);
        var mount = Node("MNT", InfluenceRole.Affected);
        NodeVersion[] cameraVersions = [Version(camera, 1), Version(camera, 2)];
        NodeVersion[] mountVersions = [Version(mount, 1), Version(mount, 2)];

        var result = ConfigurationResolver.Resolve(
            [camera, mount],
            [.. cameraVersions, .. mountVersions],
            [Impact(camera, mount)],
            [(cameraVersions[0].Id, mountVersions[0].Id), (cameraVersions[1].Id, mountVersions[1].Id)],
            new Dictionary<Guid, Guid> { [camera.Id] = cameraVersions[1].Id });

        var affected = result.Components.Single(c => c.NodeId == mount.Id);
        Assert.Equal(ResolutionStatus.Selected, affected.Status);
        Assert.Equal(mountVersions[1].Id, affected.Selected);
        Assert.True(affected.Automatic);
        Assert.True(result.Complete);
        Assert.Equal(mountVersions[1].Id, result.Selections[mount.Id]);
    }

    [Fact]
    public void Several_fitting_versions_are_left_to_the_user_C11()
    {
        var camera = Node("CAM", InfluenceRole.Influencer);
        var mount = Node("MNT", InfluenceRole.Affected);
        NodeVersion[] cameraVersions = [Version(camera, 1)];
        NodeVersion[] mountVersions = [Version(mount, 1), Version(mount, 2)];

        var result = ConfigurationResolver.Resolve(
            [camera, mount],
            [.. cameraVersions, .. mountVersions],
            [Impact(camera, mount)],
            [(cameraVersions[0].Id, mountVersions[0].Id), (cameraVersions[0].Id, mountVersions[1].Id)],
            new Dictionary<Guid, Guid>());

        // The camera has one active version, so it is chosen by itself and the mount then has two to pick from.
        Assert.Equal(ResolutionStatus.Selected, result.Components.Single(c => c.NodeId == camera.Id).Status);
        var affected = result.Components.Single(c => c.NodeId == mount.Id);
        Assert.Equal(ResolutionStatus.Choose, affected.Status);
        Assert.Equal(2, affected.Available.Count);
    }

    [Fact]
    public void Two_influencers_narrow_the_affected_node_to_the_intersection_and_an_empty_one_is_a_conflict_C10()
    {
        var camera = Node("CAM", InfluenceRole.Influencer);
        var cable = Node("CBL", InfluenceRole.Influencer);
        var mount = Node("MNT", InfluenceRole.Affected);
        NodeVersion[] cam = [Version(camera, 1)];
        NodeVersion[] cbl = [Version(cable, 1)];
        NodeVersion[] mnt = [Version(mount, 1), Version(mount, 2)];

        var result = ConfigurationResolver.Resolve(
            [camera, cable, mount],
            [.. cam, .. cbl, .. mnt],
            [Impact(camera, mount), Impact(cable, mount)],
            [(cam[0].Id, mnt[0].Id), (cam[0].Id, mnt[1].Id), (cbl[0].Id, mnt[1].Id)],
            new Dictionary<Guid, Guid>());
        Assert.Equal(mnt[1].Id, result.Components.Single(c => c.NodeId == mount.Id).Selected); // only v2 fits both

        var clash = ConfigurationResolver.Resolve(
            [camera, cable, mount],
            [.. cam, .. cbl, .. mnt],
            [Impact(camera, mount), Impact(cable, mount)],
            [(cam[0].Id, mnt[0].Id), (cbl[0].Id, mnt[1].Id)],
            new Dictionary<Guid, Guid>());
        var conflict = clash.Components.Single(c => c.NodeId == mount.Id);
        Assert.Equal(ResolutionStatus.Conflict, conflict.Status);
        Assert.Equal(2, conflict.Blockers.Count); // both influencers are the reason
    }

    [Fact]
    public void A_fixed_influencer_does_not_narrow_anything_C10()
    {
        var cable = Node("CBL", InfluenceRole.Influencer, NodeVariability.Fixed);
        var mount = Node("MNT", InfluenceRole.Affected);
        NodeVersion[] mnt = [Version(mount, 1), Version(mount, 2)];

        var result = ConfigurationResolver.Resolve([cable, mount], mnt, [Impact(cable, mount)], [], new Dictionary<Guid, Guid>());

        Assert.Equal(2, result.Components.Single().Available.Count);
    }

    [Fact]
    public void A_version_sent_that_does_not_fit_is_invalid_C12()
    {
        var camera = Node("CAM", InfluenceRole.Influencer);
        var mount = Node("MNT", InfluenceRole.Affected);
        NodeVersion[] c = [Version(camera, 1), Version(camera, 2)];
        NodeVersion[] m = [Version(mount, 1), Version(mount, 2)];

        var invalid = ConfigurationResolver.Resolve(
            [camera, mount],
            [.. c, .. m],
            [Impact(camera, mount)],
            [(c[0].Id, m[0].Id), (c[1].Id, m[1].Id)],
            new Dictionary<Guid, Guid> { [camera.Id] = c[1].Id, [mount.Id] = m[0].Id });

        Assert.Equal(ResolutionStatus.Invalid, invalid.Components.Single(x => x.NodeId == mount.Id).Status);
        Assert.False(invalid.Complete);
    }

    [Fact]
    public void Retired_versions_are_never_offered()
    {
        var camera = Node("CAM", InfluenceRole.Influencer);
        NodeVersion[] versions = [Version(camera, 1, retired: true), Version(camera, 2)];

        var result = ConfigurationResolver.Resolve([camera], versions, [], [], new Dictionary<Guid, Guid>());

        var only = Assert.Single(result.Components);
        Assert.Equal(ResolutionStatus.Selected, only.Status);
        Assert.Equal(versions[1].Id, only.Selected);
    }

    // ----- a component that is both influencer and affected (C4)

    [Fact]
    public void A_node_that_is_both_is_driven_by_its_influencer_and_then_drives_the_next_one_C4()
    {
        var sensor = Node("SEN", InfluenceRole.Influencer);
        var camera = Node("CAM", InfluenceRole.Both);
        var mount = Node("MNT", InfluenceRole.Affected);
        NodeVersion[] sensorVersions = [Version(sensor, 1), Version(sensor, 2)];
        NodeVersion[] cameraVersions = [Version(camera, 1), Version(camera, 2)];
        NodeVersion[] mountVersions = [Version(mount, 1), Version(mount, 2)];
        (Guid, Guid)[] links =
        [
            (sensorVersions[0].Id, cameraVersions[0].Id), (sensorVersions[1].Id, cameraVersions[1].Id),
            (cameraVersions[0].Id, mountVersions[0].Id), (cameraVersions[1].Id, mountVersions[1].Id),
        ];
        NodeVersion[] all = [.. sensorVersions, .. cameraVersions, .. mountVersions];
        NodeImpact[] impacts = [Impact(sensor, camera), Impact(camera, mount)];

        var waiting = ConfigurationResolver.Resolve([sensor, camera, mount], all, impacts, links, new Dictionary<Guid, Guid>());
        Assert.Equal(ResolutionStatus.Waiting, waiting.Components.Single(c => c.NodeId == camera.Id).Status);
        Assert.Equal(ResolutionStatus.Waiting, waiting.Components.Single(c => c.NodeId == mount.Id).Status);

        var resolved = ConfigurationResolver.Resolve(
            [sensor, camera, mount], all, impacts, links, new Dictionary<Guid, Guid> { [sensor.Id] = sensorVersions[1].Id });

        Assert.True(resolved.Complete);
        Assert.Equal(cameraVersions[1].Id, resolved.Components.Single(c => c.NodeId == camera.Id).Selected);
        Assert.Equal(mountVersions[1].Id, resolved.Components.Single(c => c.NodeId == mount.Id).Selected);
        Assert.True(resolved.Components.Single(c => c.NodeId == mount.Id).Automatic);
    }

    [Fact]
    public void A_loop_that_slipped_into_the_data_waits_instead_of_recursing_forever_C4()
    {
        var a = Node("A", InfluenceRole.Both);
        var b = Node("B", InfluenceRole.Both);
        NodeVersion[] versions = [Version(a, 1), Version(b, 1)];

        var result = ConfigurationResolver.Resolve(
            [a, b], versions, [Impact(a, b), Impact(b, a)], [(versions[0].Id, versions[1].Id), (versions[1].Id, versions[0].Id)],
            new Dictionary<Guid, Guid>());

        Assert.All(result.Components, c => Assert.Equal(ResolutionStatus.Waiting, c.Status));
    }

    [Theory]
    [InlineData(InfluenceRole.Influencer, true, false)]
    [InlineData(InfluenceRole.Affected, false, true)]
    [InlineData(InfluenceRole.Both, true, true)]
    public void The_role_says_which_end_of_a_relation_the_node_can_be_C4(InfluenceRole role, bool influences, bool affected)
    {
        var node = Node("N", role);

        Assert.Equal(influences, node.CanInfluence);
        Assert.Equal(affected, node.CanBeAffected);
    }
}
