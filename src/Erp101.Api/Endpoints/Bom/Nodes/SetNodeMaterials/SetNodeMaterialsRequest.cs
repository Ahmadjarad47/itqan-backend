using Erp101.Application.Features.Bom.Nodes.Commands.SetNodeMaterials;

namespace Erp101.Api.Endpoints.Bom.Nodes.SetNodeMaterials;

public sealed record SetNodeMaterialsRequest(IReadOnlyList<NodeMaterialInput> Materials);
