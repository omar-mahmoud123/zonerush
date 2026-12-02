# ZoneRush — Milestone 3

**Team 58 · Dataphase.** A local delivery marketplace website built on the Milestone 2 database
(`LocalDeliveryMarketplace_Team_00`).

- **Stack:** ASP.NET Core Razor Pages (.NET 10) with plain ADO.NET (`Microsoft.Data.SqlClient`).
- **Business logic:** every action calls the matching Milestone 2 procedure, function or view. The
  website never re-implements that logic.
- **Offline:** fonts, icons and Chart.js are bundled, so the site works without internet.

## Contents of the submission

| Path | What it is |
|---|---|
| `ZoneRush.slnx`, `ZoneRush/` | The website's source code. |
| `Team_58.sql` | Our own read-only helpers, all prefixed `t58_`. Run it after the given script and `seed_data.sql`. |
| `README.md` | This file. |

## How to run it

1. **Build the database.** In SQL Server, run these three scripts in this order:
   1. `MS3_Database_Solution.sql` (the given script; it creates `LocalDeliveryMarketplace_Team_00`).
   2. `seed_data.sql`. Its first line says `USE LocalDeliveryMarketplace_Team_XX;` — change `XX` to `00` first.
   3. `Team_58.sql`.
2. **Set the connection string.** It is `ConnectionStrings:ZoneRush` in `ZoneRush/appsettings.json`.
   Put your server, user and password there. For Windows authentication:
   ```
   Server=localhost;Database=LocalDeliveryMarketplace_Team_00;Trusted_Connection=True;TrustServerCertificate=True
   ```
3. **Start the site.** Install the .NET 10 SDK, then run:
   ```bash
   cd ZoneRush
   dotnet run --launch-profile http
   ```
   Open http://localhost:5058. You can also open `ZoneRush.slnx` in Visual Studio 2022 17.13+ or Rider and press Run.

**Times:** "open now" and the dates use SQL Server's `GETDATE()`, so the server's clock should be on
Cairo time.

## Demo accounts (from `seed_data.sql`)

Every password is `Pass@0NN`, where `NN` is the user id: for example `mona.hassan` is `Pass@001`.

| Role | Accounts |
|---|---|
| Super Admin | `mona.hassan` (1) |
| Zone Admin | `karim.adel` (2, Maadi), `hana.samir` (3, Zamalek) |
| Partner | `tarek.fouad` (4, Koshary El Tahrir); `dina.fathy` (8, Zamalek Pharmacy, Pending); `rania.ezz` (9, Sweet Corner, Suspended); `nabil.fares` (24, Nile Sweets, Rejected) |
| Rider | `ali.ibrahim` (12), `mostafa.kamal` (13) and `yehia.saad` (14), all Maadi; `ziad.nabil` (15, Zamalek); `fady.ramzy` (16, New Cairo) |
| Customer | `ahmed.salem` (17), `sara.mostafa` (18), `omar.khaled` (19), `laila.hany` (20), `youssef.amin` (21, blacklisted), `nour.tamer` (22), `farida.naguib` (23) |

## Where each requirement is

Pages live in `ZoneRush/Pages/<Role>/<Page>.cshtml` (the view) and `.cshtml.cs` (the code that calls
the database).

### 3.1 General requirements (every page)

| Req. | How it is met | Where |
|---|---|---|
| a | **Return codes.** Every procedure runs with a return-value parameter. The code picks a message that says what went wrong and how to fix it, often naming the record (e.g. "No rider is available in Zamalek right now"). Each page has its own messages per code, and `Msg.Generic` (Table 3.1) is the fallback. **No raw SQL errors.** Any `SqlException` becomes a friendly toast. | `Data/Db.cs` (`Exec`), `Infrastructure/Msg.cs`, `Infrastructure/AppPage.cs` (`Report`), `Infrastructure/DbErrorFilter.cs`, `Shared/_Toasts.cshtml` |
| b | **Navigation.** Users move through the sidebar menus, buttons and links only. Each action redirects back to its page with a success or error toast (Post-Redirect-Get). | `Shared/_Nav.cshtml`, `Shared/_Layout.cshtml` |
| c | **Start page and logins.** The start page offers Login and Register for each type (admins only log in). Each role has its own home page, and Log out is in the sidebar on every page. **Access.** Each role folder opens only for that role. The Admins page is Super Admin only. A wrong role is sent to Login with a message that explains why. | `Index`, `Login`, `Register`, `Logout`; `Program.cs` (`AuthorizeFolder`, policies) |
| d | **Ids.** The signed-in user's id comes from the login cookie and is never typed. **Own records only.** An id from a form (order, part, delivery, product, address) is used only after it is found in the user's own list (`My_Order_History`, `h_OrderSubOrders`, `My_Active_Deliveries`, `h_MyProducts`, `h_MyAddresses`). | `AppPage.Uid`, `CustomerPage.MyOrder/MySubOrder/MyAddress`, `PartnerPage.MyProduct`, `Rider/Index` |
| e | **Pick lists.** Zones, customers, admins, businesses, addresses, cards (••••1234) and vouchers are chosen from lists that show names. **Validation.** The browser checks input, and the server checks it again before calling the database: required fields, numbers, dates, 11-digit phone, 16-digit card. **Passwords.** Password fields are hidden, with a show/hide toggle. | `Infrastructure/Validate.cs`, `wwwroot/js/site.js` |
| f | **Confirmations.** A dialog says what will happen and asks for confirmation before blacklisting, suspending, rejecting, cancelling an order (it shows the refund and where it goes) and deleting an address. | `Shared/_ConfirmDialog.cshtml`, `site.js` (`form[data-confirm]`) |

### 3.2 Admin: accounts and governance

| Req. | Page | Uses |
|---|---|---|
| a | `Login` (Admin tab), then `Admin/Index`: name, role and zone. Super Admin items are hidden for a Zone Admin. | `AdminLoginValidation`, `h_GetUserId`, `h_AdminProfile` |
| b | `Admin/Approvals`: Approve or Reject on each row. | `PendingBusinessApprovals`, `Approve_Business`, `Reject_Business` |
| c | `Admin/Businesses`: filter by status and type, Suspend with a reason, Reinstate (Super Admin only). | `allBusinessProfiles`, `Suspend_Business`, `Reinstate_Business`, `h_SuspendedBusinesses` |
| d | `Admin/Admins` (Super Admin only): create an admin; move a Zone Admin to a zone. | `Create_Admin`, `Assign_Admin_Zone`, `h_AdminList`, `h_ZoneList` |
| e | `Admin/Vouchers`: issue a voucher (% or fixed); list active vouchers. | `Issue_Voucher`, `ActiveVouchers`, `h_CustomerList` |
| f | `Admin/Blacklist`: blacklist with a reason; Lift appears only on rows I set. | `Blacklist_Customer`, `Lift_Customer_Blacklist`, `h_BlacklistedCustomers` |

### 3.3 Admin: zones and platform insights

| Req. | Page | Uses |
|---|---|---|
| a | `Admin/Index`: KPI tiles, plus a red alert when order totals don't match. | `Platform_Health_Snapshot`, `Reconcile_Order_Totals` |
| b | `Admin/Zones`: all zones and fees; create a zone and change a fee (Super Admin only). | `h_ZoneList`, `Create_Zone`, `Update_Zone_Fee` |
| c | `Admin/ZoneComparison`: date range, table, charts, and "Strongest" / "Needs help" badges. | `ZoneOrderReport`, `BusinessesPerZone`, `ZoneDeliveryPerformance` |
| d | `Admin/Revenue`: pick a day (chips list the days with orders); breakdown by zone × type; platform commission. | `Daily_Revenue_Report`, `t58_OrderDays` |
| e | `Admin/Riders`: podium of the period's best riders; "falling behind" flags. | `TopRiders`, `RiderPerformanceSummary` |
| f | `Admin/Market`: best sellers; most loved vs most avoided businesses. | `TopSellingProducts`, `BusinessRatingsSummary` |

### 3.4 Partner and Rider

| Req. | Page | Uses |
|---|---|---|
| a | `Register` (Partner) and `Login` (Partner) | `Partner_Register`, `PartnerLoginValidation` |
| b | `Partner/Business`: register, or re-register after a rejection. `Partner/Index`: status banner, details, phones, and the update hours / website / phone form. | `Register_Business`, `Update_Business_Info`, `h_MyBusiness`, `h_BusinessPhones` |
| c | `Partner/Products`: add/edit, available switch, and discount (at most 50%). | `Upsert_Product`, `Toggle_Product_Status`, `Set_Product_Promotion`, `h_MyProducts` |
| d | `Partner/Performance`: revenue per product for a period, plus the star histogram. | `BusinessSalesReport`, `BusinessFeedbackOverview` |
| e | `Register` (Rider), `Login` (Rider), and the online/offline switch on `Rider/Index`. | `Rider_Register`, `RiderLoginValidation`, `Set_Rider_Availability`, `h_RiderProfile` |
| f | `Rider/Index`: a card per delivery with a Placed → Assigned → Picked up → Delivered stepper and one next-action button. | `My_Active_Deliveries`, `Mark_Picked_Up`, `Mark_Delivered` |
| g | `Rider/Performance`: earnings, speed chart, rating summary and history for a period. | `My_Earnings`, `My_Rating_Summary`, `My_Delivery_History` |

### 3.5 Customer: account, cart and checkout

| Req. | Page | Uses |
|---|---|---|
| a | `Register` (Customer), `Login` (Customer), and `Customer/Index` (name, wallet, active address). | `Customer_Register`, `CustomerLoginValidation`, `h_CustomerProfile` |
| b | `Customer/Addresses`: add, edit, delete, make active. | `Add_Customer_Address`, `Update_Delete_Customer_Address`, `Change_Active_Address`, `h_MyAddresses` |
| c | `Customer/Cards`: save a card; only ••••last 4 is shown. | `Add_Card`, `h_MyCards` |
| d | `Customer/Business` (add with quantity 1–10 and a note) and `Customer/Cart` (create, remove). | `Create_Cart`, `Add_To_Cart`, `Remove_From_Cart`, `h_MyActiveCart`, `h_CartItems` |
| e | `Customer/Cart`: choose method, card and voucher; a "how your total is built" receipt; place the order. | `Calculate_Voucher_Discount`, `Checkout_Cart`, `h_MyCards`, `t58_CartBreakdown` |

### 3.6 Customer: browsing, orders and feedback

| Req. | Page | Uses |
|---|---|---|
| a | `Customer/Browse` (search or category) and `Customer/Business` (details, open-now, products). | `Search_Platform`, `Nearby_Businesses_By_Category`, `BusinessRatingsSummary`, `h_BusinessDetails`, `h_BusinessProducts`, `t58_ProductCategories` |
| b | Hearts on products and businesses; `Customer/Favorites`; "Recommended for you" on `Customer/Index`. | `Toggle_Favorite`, `My_Favorites`, `Recommended_Products`, `t58_MyFavoriteBusinesses` |
| c | `Customer/Orders`: each part has a stepper, its rider and an ETA. The ETA logic is in `Infrastructure/Eta.cs`: before pickup it is the later of *assigned + expected time* and *now + the zone's average*; after pickup it is *pickup + the zone's average*. The ETA shows what it is based on. | `My_Order_History`, `h_OrderSubOrders`, `ZoneDeliveryPerformance` |
| d | `Customer/Orders`: Cancel (the dialog shows the refundable amount and where it goes); Reorder to one of my addresses. | `Cancel_Order`, `Reorder`, `t58_OrderRefundPreview` |
| e | `Customer/Orders`: feedback form and rider stars on delivered parts. | `Submit_Feedback`, `Rate_Rider` |

## Our helpers (`Team_58.sql`)

All are read-only. They only feed pages; they hold no business rules.

| Helper | Used by | What it gives |
|---|---|---|
| `t58_ProductCategories` | Browse | Categories of available products in Active businesses, with counts. |
| `t58_CartBreakdown(@cart_id)` | Cart | Per business in the cart: subtotal, the zone's delivery fee, open-now, and whether all items are available. Used for the receipt and to explain a blocked checkout. |
| `t58_MyFavoriteBusinesses(@customer_id)` | Favorites, Business, Browse | Favorite businesses (`My_Favorites` lists products only). |
| `t58_OrderRefundPreview(@order_id)` | Orders | Paid, already refunded and refundable amounts, and where the refund goes, for the cancel dialog. |
| `t58_UserName(@user_id)` | Login | The display name of a partner or rider. |
| `t58_OrderDays` | Revenue | The days that have orders, for the day chips. |

## Code map

```
ZoneRush/
  Program.cs                 auth (cookie + role policies), folder protection, error filter
  Data/Db.cs                 Exec (procedures, returns the return code), Query / One / Scalar (views, functions)
  Infrastructure/            AppPage base class, Msg (return-code messages), Validate, DbErrorFilter,
                             Eta, Fmt (money/dates), Icons, ChartData, CustomerPage / AdminPage / PartnerPage
  Pages/                     Index, Login, Register, Logout, Error
  Pages/Admin|Partner|Rider|Customer/   one folder per role
  Pages/Shared/              layouts, navigation, toasts, confirm dialog, stepper, product tile
  wwwroot/                   css/zonerush.css, js/site.js, img (logo), fonts (Poppins), lib (Chart.js)
```
