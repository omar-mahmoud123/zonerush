namespace ZoneRush.Infrastructure;

/// <summary>
/// Spec 3.6c: predicts when a part of an order that is on its way will arrive, from data the
/// database already has: the business's expected delivery time (h_OrderSubOrders) and the
/// real average pick-up-to-door time of the order's zone (ZoneDeliveryPerformance).
/// </summary>
public static class Eta
{
    public record Estimate(DateTime Arrival, string Basis);

    /// <param name="status">SubOrder status.</param>
    /// <param name="orderDate">When the order was placed.</param>
    /// <param name="assignedAt">When a rider was assigned (null if none yet).</param>
    /// <param name="pickedUpAt">When the rider picked it up (null if not yet).</param>
    /// <param name="expectedMinutes">The business's expected delivery time, in minutes.</param>
    /// <param name="zoneAvgMinutes">The zone's real average delivery (tracking) time, if it has any deliveries.</param>
    /// <param name="zoneName">The order's zone, for the explanation.</param>
    public static Estimate? Predict(string status, DateTime orderDate, DateTime? assignedAt, DateTime? pickedUpAt,
                                    int expectedMinutes, decimal? zoneAvgMinutes, string zoneName, DateTime now)
    {
        if (status is "Delivered" or "Cancelled") return null;

        var ride = zoneAvgMinutes.HasValue ? (double)zoneAvgMinutes.Value : expectedMinutes / 2.0;
        var rideText = zoneAvgMinutes.HasValue
            ? $"riders in {zoneName} usually take {zoneAvgMinutes.Value:0} min from pick-up to door"
            : $"no past deliveries in {zoneName} yet, so we assume half of the business's {expectedMinutes} min";

        if (status == "Picked Up" && pickedUpAt.HasValue)
        {
            var at = pickedUpAt.Value.AddMinutes(ride);
            if (at < now) at = now.AddMinutes(2); // running late: it is close
            return new Estimate(at, $"Picked up at {Fmt.Clock(pickedUpAt)}; {rideText}.");
        }

        // Not picked up yet: the business's expected delivery time from when the part was
        // assigned, but never sooner than a full ride from now.
        var start = assignedAt ?? orderDate;
        var byBusiness = start.AddMinutes(expectedMinutes);
        var byRide = now.AddMinutes(ride);
        var eta = byBusiness > byRide ? byBusiness : byRide;
        return new Estimate(eta,
            $"The business usually delivers in {expectedMinutes} min; {rideText}.");
    }
}
