/* =====================================================================================
   Team 58 (Dataphase) - ZoneRush - Milestone 3 helper objects
   Run after the given database script (MS3_Database_Solution.sql) and seed_data.sql.
   All objects are read-only helpers for the web pages; they contain no business rules
   and never change data. Every object is prefixed with t58_.
   ===================================================================================== */
USE LocalDeliveryMarketplace_Team_00;
GO

DROP VIEW IF EXISTS t58_ProductCategories;
DROP FUNCTION IF EXISTS t58_CartBreakdown;
DROP FUNCTION IF EXISTS t58_MyFavoriteBusinesses;
DROP FUNCTION IF EXISTS t58_OrderRefundPreview;
DROP FUNCTION IF EXISTS t58_UserName;
DROP VIEW IF EXISTS t58_OrderDays;
GO

-- t58_ProductCategories
-- The product categories a customer can browse by (Nearby_Businesses_By_Category):
-- categories of available products sold by Active businesses.
CREATE VIEW t58_ProductCategories
AS
SELECT p.category,
       COUNT(DISTINCT p.business_id) AS business_count,
       COUNT(*) AS product_count
FROM Product p
INNER JOIN Business b ON b.business_id = p.business_id
WHERE p.is_available = 1 AND b.status = 'Active'
GROUP BY p.category;
GO

-- t58_CartBreakdown
-- How the total of a cart is built before checkout: one row per business in the cart with
-- its items subtotal and the delivery fee of the cart's address zone (one fee per business,
-- as in Checkout_Cart), plus whether the business is open now and orderable.
CREATE FUNCTION t58_CartBreakdown (@cart_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT b.business_id,
           b.name AS business_name,
           b.status AS business_status,
           dbo.h_IsBusinessOpen(b.opening_hour, b.closing_hour, CAST(GETDATE() AS TIME)) AS is_open_now,
           b.opening_hour,
           b.closing_hour,
           SUM(ci.quantity) AS item_count,
           SUM(ci.quantity * (p.price - p.discount_amount)) AS items_subtotal,
           MAX(z.delivery_fee) AS delivery_fee,
           MIN(CAST(p.is_available AS INT)) AS all_items_available,
           CASE WHEN MAX(b.zone_id) = MAX(a.zone_id) THEN 1 ELSE 0 END AS same_zone
    FROM CartItem ci
    INNER JOIN Cart c ON c.cart_id = ci.cart_id
    INNER JOIN Address a ON a.address_id = c.address_id
    INNER JOIN Zone z ON z.zone_id = a.zone_id
    INNER JOIN Product p ON p.product_id = ci.product_id
    INNER JOIN Business b ON b.business_id = p.business_id
    WHERE ci.cart_id = @cart_id
    GROUP BY b.business_id, b.name, b.status, b.opening_hour, b.closing_hour
);
GO

-- t58_MyFavoriteBusinesses
-- The businesses a customer marked as favorite (My_Favorites lists products only).
CREATE FUNCTION t58_MyFavoriteBusinesses (@customer_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT b.business_id,
           b.name AS business_name,
           z.zone_name,
           b.status,
           CASE WHEN b.status = 'Active' THEN 1 ELSE 0 END AS is_orderable
    FROM Favorite_Business fb
    INNER JOIN Business b ON b.business_id = fb.business_id
    INNER JOIN Zone z ON z.zone_id = b.zone_id
    WHERE fb.customer_id = @customer_id
);
GO

-- t58_OrderRefundPreview
-- What cancelling an order gives back: the paid amount, what was refunded already,
-- what is still refundable and whether it goes back to the wallet (Card/Wallet) or not (Cash).
CREATE FUNCTION t58_OrderRefundPreview (@order_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT p.order_id,
           p.method,
           p.amount AS paid_amount,
           p.refunded_amount,
           p.amount - p.refunded_amount AS refundable_amount,
           CASE WHEN p.method <> 'Cash' THEN 1 ELSE 0 END AS refund_to_wallet
    FROM Payment p
    WHERE p.order_id = @order_id
);
GO

-- t58_UserName
-- The full name of the signed-in user, shown in the page header (partners and riders).
CREATE FUNCTION t58_UserName (@user_id INT)
RETURNS VARCHAR(100)
AS
BEGIN
    RETURN (SELECT first_name + ' ' + last_name FROM Users WHERE user_id = @user_id);
END;
GO

-- t58_OrderDays
-- The days that have orders, so the admin can pick a day for Daily_Revenue_Report.
CREATE VIEW t58_OrderDays
AS
SELECT CAST(order_date AS DATE) AS order_day,
       COUNT(*) AS number_of_orders
FROM Orders
GROUP BY CAST(order_date AS DATE);
GO
