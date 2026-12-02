using ZoneRush.Data;

namespace ZoneRush.Infrastructure;

/// <summary>Shared lookups for the customer pages. Everything is read for the signed-in customer only.</summary>
public abstract class CustomerPage : AppPage
{
    public Row? Profile { get; set; }

    /// <summary>h_CustomerProfile: name, wallet balance, active address and zone.</summary>
    protected async Task<Row?> LoadProfile() =>
        Profile = await Db.One("SELECT * FROM dbo.h_CustomerProfile(@id)", new { id = Uid });

    /// <summary>h_MyActiveCart: the Active cart of my active address (null if none).</summary>
    protected async Task<int?> ActiveCartId()
    {
        var v = await Db.Scalar("SELECT dbo.h_MyActiveCart(@id)", new { id = Uid });
        return v == null ? null : Convert.ToInt32(v);
    }

    /// <summary>Spec 3.1d: an order id is used only if it is one of my orders (My_Order_History).</summary>
    protected async Task<Row?> MyOrder(int orderId) =>
        await Db.One("SELECT * FROM dbo.My_Order_History(@id) WHERE order_id = @o", new { id = Uid, o = orderId });

    /// <summary>A part of one of my orders (h_OrderSubOrders of an order I own).</summary>
    protected async Task<Row?> MySubOrder(int orderId, int subOrderId)
    {
        if (await MyOrder(orderId) == null) return null;
        return await Db.One("SELECT * FROM dbo.h_OrderSubOrders(@o) WHERE suborder_id = @s", new { o = orderId, s = subOrderId });
    }

    protected async Task<Row?> MyAddress(int addressId) =>
        await Db.One("SELECT * FROM dbo.h_MyAddresses(@id) WHERE address_id = @a", new { id = Uid, a = addressId });
}
