using Amiki.Domain.Activity;

namespace Amiki.Api.Endpoints;

/// <summary>What Amy shares of your activity: /api/shared-activity (one item: get / save / delete).</summary>
public static class ActivityEndpoints
{
    public static void MapActivity(this RouteGroupBuilder api) => api.MapEntity<SharedActivity>("shared-activity");
}
