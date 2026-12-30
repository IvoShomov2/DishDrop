# Specification of the initial working version

## Sources and status

The agreed product scope comes from the supplied `DishDrop_Etap_1_Nachalna_Versia.docx` and `DishDrop_Badeshto_Nadgrazhdane.docx`, decisions dated 16.11.2026. The Word files are outside the repository. Here, the initial document defines the scope; the second describes only [deferred enhancements](future-improvements.md). No direct contradiction between them was found. Subsequent explicitly approved decisions on Q1–Q5 and Q7 from the discussion take precedence where they differ from the original text. Q6 is approved as a target model of 21 business + 7 Identity tables; see [database-target-model.md](database-target-model.md). The approved simplified EF structure and migrations are implemented; legacy mappings and the technical migration boundaries remain in the database change plan. Product rules do not by themselves prove an implemented workflow.

This specification defines the **approved initial-version requirements**, not a claim that every workflow is complete. Through PR #14, authentication, restaurant applications/Admin review, owner information/schedule/coverage, category/dish management and the address-first public catalog/menu are implemented on the simplified schema. Merged PR #17 adds owned saved addresses, profile validation and Identity password change; merged PR #18 introduces the English Midnight Orange UI. PR #19 merged the persistent Customer cart. Merged PR #20 adds checkout and order creation on the same schema. Merged PR #21 adds My Orders with customer order history, details and cancellation before acceptance. F8 adds restaurant order review and preparation. The [development plan](development-plan.md) distinguishes those slices from postponed work; the [database change plan](database-change-plan.md) records schema implementation and historical transfer decisions. This is agreed scope from the discussion, not a claim of approval by the diploma consultant.

School Stage 1 is the concept and technical foundation. The expression “Stage 1 of implementation” in Word means the initial working version and does not require all its screens to be ready for the school's initial deadline. This documentation uses the distinct names “school Stage 1” and “initial working version.”

## Goal and boundaries

A customer orders food from a restaurant in Sofia, the owner processes the order, and the courier delivers it and collects cash payment. The administrator manages applications, suspensions, and problem cases.

- One city: Sofia. In the initial working version, all 24 administrative districts of Sofia will be preloaded as areas. The existing explicit reference provisioner contains the officially verified list; migration/startup alone does not populate it. Automatic reference seeding is postponed.
- One owner has one restaurant, and each restaurant has one owner. There are no employees.
- The catalog is restaurant → categories → dishes. The word “меню” in the interface means this catalog, not a separate Menu entity.
- One price per portion, without sizes, variants, paid options, or a minimum amount.
- One common fee in euros per restaurant, one active delivery per courier, and one single-restaurant cart.
- No maps/GPS, chat/ticket system, reviews, favorites, cuisine/rating filters, separate notifications, status emails, or real-time updates.

## Registration, roles, and applications

The technical names of the four roles remain Customer, Restaurant (owner), Courier, and Admin.

| Account/application | Agreed permission or restriction |
| --- | --- |
| Public registration | Every new user receives customer rights. Email is required and unique. Admin is not granted publicly. |
| Permitted combinations | Customer; Customer + Restaurant; Customer + Courier. Restaurant + Courier together is not permitted. |
| Admin | Created separately and has only Admin. Does not combine with Customer, Restaurant, or Courier or apply for them. The restriction is checked on the server. |
| Owner applicant | Submits the restaurant's name, description, physical district, address, phone number, and required common delivery fee (0–99.99 EUR, up to two decimal places). The fee can be corrected when editing a rejected application. |
| Courier applicant | Submits phone number, vehicle, and covered areas. |
| Before approval | No corresponding additional rights. The existence of a profile/restaurant is not approval. |
| Approval/rejection | Admin approves or rejects with a reason. After rejection, the same application is edited and submitted. A second restaurant is not created. |
| Incompatibility | Checked during application and approval, not only by hiding UI. |

The technical Slug is generated server-side as `restaurant-<GUID>`, remains unchanged on editing/resubmission, and is never an editable form field or proof of ownership. Its database unique constraint is retained.

Stage 2 authentication implements sign-in without confirmed email: RequireConfirmedAccount=false and RequireConfirmedEmail=false. Public registration grants exactly Customer atomically. EmailConfirmed is not artificially set to true; actual email confirmation remains deferred.

**Acceptance REG:** registration grants only the agreed customer rights; duplicate email is rejected; sign-in works without email confirmation under the new setting; no bulk confirmation of old accounts; unapproved/rejected applicants receive no privileges; resubmission uses the same record; incompatible roles are rejected on the server, including under concurrent actions.

## Customer rights

The customer manages their own name, phone number, addresses, and cart, browses restaurants/the catalog, submits orders, and sees their own statuses and history. They may cancel only a “Нова” order. They do not edit an already submitted order: they cancel when permitted and place a new one.

My Orders at `/CustomerOrders` separates active and historical orders and displays the actual status/payment state, original restaurant and item snapshots, delivery address, contact details, note, totals and recorded status history with UTC timestamps. Cancellation requires explicit confirmation; repeated or stale submissions cannot change an order twice or duplicate history.

Customer alone does not authorize restaurant or delivery management. There is no access to other users' addresses, carts, or orders through a substituted ID.

**Acceptance CUSTOMER:** all actions are limited to the current user; ID/form substitution is refused; customer rights do not grant owner/courier actions; cancellation after acceptance is refused. The owner may order as Customer from their own restaurant under the same checkout, delivery, and cash rules — resolved Q1.

## Owner and restaurant

The owner manages only their own restaurant: information, image via URL, schedule, areas, fee, categories, dishes, and availability. They may temporarily stop new orders. They see orders/history only for their own restaurant, accept/reject a new order with a reason for rejection, and set preparation.

They do not change submitted quantities, prices, or addresses, assign roles, or mark the delivery as completed. The global Restaurant role alone does not prove ownership: future services check OwnerId, approval, and eligibility for the specific action. With only administrative restaurant suspension, the owner may process already accepted orders through “Готова за вземане” and retains customer rights if the account is active and no blocking has been requested. When blocking is requested, only permitted completion under Q7 remains; customer actions are not permitted.

**Acceptance OWNER:** unique owner–restaurant correspondence, including on reapplication; another owner's restaurant/order ID is refused; with only professional restaurant suspension and an active account without a blocking request, the owner retains customer rights and may finish already accepted orders through “Готова за вземане”; actions outside the agreed statuses/fields are refused. When blocking is requested, only permitted completion under Q7 remains; final blocking takes effect afterwards.

Current owner-management slice: approved owners with the current Customer + Restaurant roles, an active account and no pending block can access `/MyRestaurant`. A professionally suspended restaurant has a read-only overview; management saves require administrative activity and do not reactivate it. Information, weekly schedule, delivery coverage and acceptance preference save separately with rowversion checks for versioned entity writes. Coverage saves require at least one active district and retain existing links by toggling IsActive. Other incomplete sections do not block an information/schedule save. Restaurant image URLs use the existing 500-character storage limit (HTTP/HTTPS, optional); the 2048-character Q4 rule below is for dish images, not restaurant images. Editing retains the owner, slug, approval/admin state, creation time and approval history. The acceptance toggle changes only the stored preference; schedule, coverage and later checkout checks still determine order eligibility. Category/dish CRUD and public browsing have subsequently been implemented. Restaurant Orders at `/MyRestaurant/Orders` displays own New, active and historical orders and immutable snapshots, including customer notes. It supports explicit New acceptance/rejection and sequential preparation to Ready. Pending-block owners can see and complete only Accepted/Preparing orders; suspended restaurants can finish accepted orders, but cannot accept or reject New orders. Restaurant information, schedule, coverage and menu saves never change existing orders.

## Categories, dishes, schedule, and areas

Each dish has a name, description, image via URL, one price per portion, category, availability, and quantity as free text, for example “350 г”, “500 мл”, “1 бр.”. There are no separate Menu, DishVariant, option groups/options, or separate sizes. Required fields and limits are approved under Q4 in the section below. The image via URL is optional. Allergen information is entered in the description as text; there is no separate selection list or separate allergen tables in the target model — resolved Q5.

Each day has either a day off or one interval. Closing is after opening on the same day. No overnight hours, multiple intervals, or holiday exceptions. The schedule is local to Europe/Sofia.

The owner selects covered areas in Sofia. The restaurant's common fee applies to all of them, is in euros, and may be 0 but not negative. There is no minimum order amount.

Current owner-menu slice: `/MyRestaurant/Menu` implements category/dish management for eligible approved owners, with read-only viewing for a suspended restaurant. It uses the existing entities and constraints, server-rendered forms without custom JavaScript, normalized category uniqueness and rowversion protection. Ordered dishes are deactivated with their history intact. Cart references refuse physical deletion and offer explicit deactivation without removing cart records. Public catalog and cart are implemented as separate slices; ordering remains future work.

**Acceptance CATALOG-EDIT:** categories and dishes belong only to the owner's restaurant; one portion price and text quantity; no forms for variants/options/separate menus; an invalid/overnight or second daily interval is refused; one non-negative fee; areas outside the agreed list cannot be assigned. Deletion rules are separated below.

## Address-first home and customer journey

The address-first browsing journey is implemented at `/`, `/Restaurants/Location`, `/Restaurants` and `/Restaurants/{id}`. It uses real owner-managed restaurant/category/dish records. Profile, owned saved-address management and the cart are implemented; checkout creates orders and My Orders displays customer order history; restaurant order processing is implemented; courier applications remain separate work. Existing Identity and restaurant-application routes and eligibility remain unchanged; no application database contents are asserted here.

1. **Home:** present DishDrop as a restaurant food-delivery service for Sofia, with the main heading “Great food. Delivered.” and primary action “Find food”. Include login/registration navigation and a short “How DishDrop works” section explaining address/district selection, restaurant/menu browsing, and ordering when separately implemented. Partner entry points distinguish the existing restaurant application from future courier applications. Anonymous restaurant applicants use the existing authentication flow before the protected application; all existing eligibility checks remain. Admin retains separate administrative navigation and no customer application actions. Follow the [design](design.md#4-phase-a--existing-screens); Glovo interaction references do not expand DishDrop beyond restaurant delivery in Sofia. No supermarkets, pharmacies, other cities, ratings, promotions, or unsupported delivery-time claims.
2. **Select delivery location:** the visitor enters street and number (the approved 5–200-character street/number field) and manually selects one of Sofia's 24 active administrative districts from existing reference records. Do not infer the district from address text or use geocoding, map APIs, GPS, or browser-location permission. An authenticated eligible Customer can select their own saved address or enter a different temporary location; another user's address is never accessible. Anonymous selection does not create a `CustomerAddress` row. The approved browsing selection is held in server-side ASP.NET Core Session with a 30-minute sliding idle timeout. Only a protected session identifier is sent in the cookie; street/number and district ID remain server-side. The district and stored fields are revalidated on subsequent catalog/menu requests; an expired or invalid selection returns to address selection. The address is not included in URLs or logs and no saved-address row is created. This is temporary browsing context, not a complete checkout address.
3. **Public catalog:** keep the selected street/number and district visible in the catalog header, with an explicit way to change them. Show approved, administratively active restaurants with an active `RestaurantDeliveryArea` coverage row for the selected active district. `Restaurant.DeliveryAreaId` is the physical restaurant district and must not substitute for delivery coverage. Cards show the real restaurant name, image (or honest missing-image state), common delivery fee, and textual ordering availability. Closed and temporarily paused restaurants remain visible with the existing explanations; administratively suspended restaurants remain hidden. If none serve the district, show an honest empty state without invented restaurants or fake business data. Previously approved name search remains in scope.
4. **Restaurant menu:** visitors browse the eligible restaurant's categories and dishes without login. Display dish name, image or fallback, description (including allergen text), portion text, price, and availability under the approved model. Preserve catalog visibility rules: unavailable dishes remain visible but cannot be added; closed/paused restaurants do not become orderable through a direct request.
5. **Ordering is separate:** sending an order requires an authenticated eligible Customer. Browsing selection alone is neither checkout validation nor automatically a complete delivery address. Checkout revalidates the customer's own address, required recipient/contact/address fields, active district, active restaurant coverage, approval, activity, schedule, order acceptance, prices, fees, availability, and all existing CHECKOUT rules. Changing delivery location must not silently clear the cart, replace its restaurant, or promise delivery to an unsupported area. Existing restaurant-change clearing confirmation and price/fee reconfirmation rules remain; location selection does not bypass them.

**Acceptance HOME-ADDRESS:** the home displays the approved English heading and primary action, sign-in/registration navigation, “How DishDrop works”, and clearly identified restaurant/courier partner entry points. Only implemented actions have working navigation; future courier functionality is labeled as not yet available rather than given an invented route. Existing roles, application eligibility, and separate Admin navigation remain enforced. No excluded sectors, cities, ratings, promotions, or unverified delivery estimates appear.

**Acceptance ADDRESS-SELECT:** a street/number and an explicitly selected active district are required to establish the browsing location; missing/invalid input and an inactive/unknown district are refused with correctable errors. No district is guessed and no location-permission prompt occurs. Catalog selection remains visible and changeable. Anonymous selection creates no saved-address row; saved-address selection verifies current-user ownership and active district. Selected saved data is re-read on catalog/menu requests; editing refreshes it, while deletion or ineligibility requires reselection. Logout and successful account sign-in clear browsing keys without deleting saved addresses. The explicitly approved Session selection has a 30-minute idle timeout and is isolated between visitors; missing/expired context and a no-longer-active district require reselection.

**Acceptance CATALOG-LOCATION:** an approved active restaurant serving the selected district through active coverage is eligible even when its physical district differs; one merely located in that district without active coverage is excluded. Inactive coverage, unapproved restaurants, and administrative suspension are excluded. Closed/temporarily paused restaurants have truthful availability text and cannot bypass ordering restrictions. No matches produce a genuine empty state; no fabricated data is substituted. Categories and the specified dish information are publicly browsable under the same visibility rules, without requiring login for browsing.

**Acceptance LOCATION-CHECKOUT:** an anonymous or otherwise ineligible account cannot send an order. Browsing location never substitutes for complete owned-address validation or fresh district/coverage/price/availability checks. Changing location does not silently mutate cart contents or restaurant and does not guarantee unsupported delivery; existing confirmations remain mandatory. The cart preserves its contents when the location changes; order submission independently validates the selected owned saved address or one-time checkout address.

The Stage 2 demonstration target is **Home → select address/district → eligible restaurants → restaurant menu**, backed by real data supplied through separately assigned owner management and category/dish CRUD. Stage 3 cart and checkout slices are implemented. Delivery operations remain separate work. Dependencies are in the [development plan](development-plan.md#stage-2-address-first-demonstration). The [target model](database-target-model.md#relationships-and-constraints) already separates physical district, coverage, and owned saved addresses; this journey adds no schema requirement.


### Implemented profile and saved addresses

The existing Identity profile page edits names (2–50 characters after trimming) and an optional phone (7–15 digits, optional leading plus, spaces/hyphens); email is read-only. Password change uses Identity with the current password and the existing password policy. Saved addresses at `/CustomerAddresses` support owned list/add/edit/delete with confirmation and POST/antiforgery. Street/number is trimmed and 5–200 characters; optional entrance/floor/apartment are up to 20 and instructions up to 500. The active district is explicitly selected. There are no labels/default-address fields or schema changes. Eligible Customer combinations retain these rights; Admin, inactive and pending-block accounts cannot manage/select saved addresses. Browsing selection is not a checkout address.

## Public catalog

Visitors browse without signing in; submitting an order requires sign-in. Approved active restaurants covering the selected area are displayed. Closed restaurants remain visible as “Closed”; those temporarily stopping new orders have the English availability label “Temporarily paused”. Administratively suspended restaurants are hidden.

Unavailable dishes are visible but cannot be added. Restaurant search by name and category browsing are available, without cuisine/rating filters.

**Acceptance CATALOG-VIEW:** these visibility rules are checked through direct HTTP requests as well, not only buttons; area selection filters coverage; a closed/temporarily stopped restaurant cannot bypass checkout checks; an administratively suspended restaurant is hidden and accepts no new orders without blocking fulfillment of already accepted ones; unavailable dishes cannot be added; search and categories work without sign-in.

## Cart and order submission

The cart contains products from one restaurant. On a change, the customer confirms clearing it; refusal preserves the current cart. Quantities are integers 1..99, and a line item is removed separately.

### Implemented cart

Eligible Customers, including the approved Customer + Restaurant and Customer + Courier combinations, can add dishes from a public menu and manage their own cart at `/Cart`. An active account without a pending block is required; anonymous visitors sign in before adding, and Admin has no cart access. Repeated additions of the same dish merge into one line, up to 99 portions. The cart persists across logout/login and location changes. Clearing the whole cart and replacing a different restaurant require an explicit confirmation; cancel leaves it intact. All mutations use POST and antiforgery protection, and the server derives the account from authentication.

Additions and quantity increases require the current active browsing district, active coverage, approved and administratively active restaurant, open Sofia schedule, acceptance preference, and active category and active available dish. Existing items remain saved when those conditions change; warnings identify unavailable items or restaurant/location restrictions. Decreases, removals and confirmed clearing do not require a valid delivery location or available dish. The shopping cart displays current unit prices, line totals, subtotal, one common delivery fee and total in EUR with two decimal places. These values do not reserve prices or availability.

**Acceptance CART:** anonymous and ineligible requests cannot mutate a cart; ownership, invalid IDs and quantities are enforced on the server. Repeated/concurrent additions do not create duplicate lines or duplicate carts; stale mutations and failed replacements leave newer/original data intact. Confirmation is required to clear or replace a cart. Address changes and logout preserve items, price and fee changes are reflected in current totals, and unavailable items remain removable. Cart mutations do not create orders. Checkout is a separate submission.

### Checkout and order submission

Submission selects an owned saved address or a one-time delivery address entered directly in checkout, together with a contact phone number and optional note. The customer may optionally choose “Save this address for future orders” (unchecked by default). A one-time address is stored only in the order delivery snapshot. Opting in creates a saved address atomically with the order and cart clearing. Both address choices require the approved street/number and optional address detail limits, an active district, and restaurant coverage. Submitted details remain on the form during validation or price reconfirmation. The area is selected from a list; the street and remaining address are entered separately. There is no geocoding or automatic map-based street verification.

The final amount is the sum of portion prices multiplied by quantities plus the common restaurant fee. There is no minimum threshold. Prices, availability, schedule, order acceptance, approval, and area coverage are checked again on the server.

If a price or fee changes, the customer sees the new amount and confirms it. An unavailable dish blocks submission until removed. Repeated clicking, a repeated request, or reloading does not create a duplicate. After success, the cart is cleared and the order number is shown.

The order retains snapshots: the restaurant, dish names/prices, quantities, fee, recipient name/phone number, and address. Future catalog/profile changes do not change this data.

**Acceptance CHECKOUT:** refusal for another customer's address, substituted price/amount, invalid quantity, unsuitable area, or ineligible restaurant; explicit confirmation on recalculation; one order for repeated/concurrent requests; atomically created snapshots, amounts, and related records; the correct cart is cleared after a successful commit. The checkout slice implements these checks. Recipient name comes from the current account profile; the selected saved or one-time address, its instructions where present, contact phone and optional order note are copied into snapshots. The order starts New, with Pending cash payment and unassigned AwaitingCourier delivery and initial histories. A delivery is claimable only under the later approved ready-order workflow.

## Statuses and responsibilities

The names in the table are product statuses. Technical enum names/numeric values and migration of old statuses are planned separately, without automatic renaming or reordering.

| Status/transition | Actor and condition |
| --- | --- |
| Нова | The system on successful submission |
| Нова → Приета | The restaurant owner according to eligibility for acceptance |
| Приета → Приготвя се → Готова за вземане | The owner, sequentially; permitted for already accepted orders even after restaurant suspension if the account is not finally blocked, including when blocking is requested under Q7 |
| Готова за вземане → В доставка | The assigned courier at pickup; professional suspension or restaurant suspension does not prohibit finishing the already assigned delivery |
| В доставка → Доставена | Only the assigned courier confirms successful delivery and collected money; the same completion right applies if the account is not finally blocked, including when blocking is requested under Q7. Admin has no action for this transition |
| Нова → Отказана | The eligible owner, with explicit confirmation and a trimmed reason of 3–500 characters. Unpaid Pending cash payment and unassigned AwaitingCourier delivery change to Cancelled atomically; Order and Delivery histories retain actor, UTC time and reason. Inconsistent or already paid records prevent rejection. |
| Нова → Отменена | The eligible customer before acceptance, with explicit confirmation and a trimmed reason of 3–500 characters. Unpaid Pending cash payment and unassigned AwaitingCourier delivery change to Cancelled atomically; Order and Delivery histories retain actor, UTC time and reason. Inconsistent or already paid records prevent cancellation. |
| В доставка → Неуспешна | Admin through the administrative panel when the customer does not receive the order after pickup from the restaurant; recording the reason and whether money was collected is mandatory, without erasing previously recorded collection |

Claiming is recorded separately from Order.Status: the order remains “Готова за вземане” until the food is picked up. “Проблем” describes a situation, not a separate status. Arbitrary jumps are not permitted. Representation of current RequiresResolution/Failed and old records is specified in the schema plan; a missing new technical enum name does not authorize an additional product status.

**Acceptance STATUS:** each transition checks the previous state, actor, ownership, and eligibility for the specific action. No general professional-activity check prohibits permitted completion after restaurant/courier suspension. When blocking is requested, new orders/acceptances/claims are prohibited immediately. The owner finishes only already accepted orders through “Готова за вземане”, and the courier finishes the already assigned delivery. After completion, the account is fully blocked and its active sessions are terminated; without current work, this happens immediately. Requested blocking and a finally blocked account are distinct states. IsBlockPending for the request and IsActive for final blocking are approved; atomic checks follow the [target model](database-target-model.md) and the separate technical design. A concurrent stale command is refused; history is created with time and actor, and for rejection/cancellation/problem, a reason as well. Only the assigned courier confirms “Доставена”; Admin has no such action. The “В доставка → Неуспешна” transition is performed by Admin through the administrative panel for an order not received after pickup and requires a reason and an account of whether money was collected, without erasing previously recorded collection. There is no “Проблем” status. An enum alone does not enforce this process.

## Courier, claiming, and personal data

After approval, the courier manages their own name, phone number, availability, and covered areas. They see ready unclaimed deliveries only in those areas, claim one, and see their own history. They do not change order contents/amounts or complete other couriers' deliveries.

Before claiming, they see only the number, restaurant name and address, area, and final amount to collect. The customer's name, exact address, and phone number are provided after claiming. This restriction applies to server models/responses, not just hidden text in a View.

Only an active, approved, and free courier in the area may claim. Concurrent requests do not assign two couriers to one delivery or two active deliveries to one courier. Before pickup, they may release it with a reason, making the delivery free; Admin may also release it before pickup.

With only administrative courier suspension and an active account without a blocking request, they do not claim new deliveries but finish the already assigned one and retain customer rights. When blocking is requested, only completion of the already assigned delivery under Q7 remains; customer actions are not permitted. Restaurant suspension does not prohibit an eligible courier from claiming, picking up, and delivering an already accepted order; claiming still requires “Готова за вземане”, the covered area, approval, a free active courier, and the other restrictions. The right to finish an assigned delivery does not authorize a suspended courier to claim another.

After pickup, the courier does not release the delivery or declare failure themselves. If the customer does not receive the order after pickup from the restaurant, the courier contacts Admin by phone. Admin marks it “Неуспешна” through the administrative panel with a mandatory reason and an account of whether money was collected, without erasing previously recorded collection. Successful delivery is confirmed only by the assigned courier; Admin has no action to complete it as “Доставена”. No chat or separate ticket system.

**Acceptance DELIVERY:** protected customer data is not returned before claiming; a new claim is refused for another courier's/already claimed delivery, lack of area/approval/professional activity, or a current active delivery. A suspended courier does not claim a new one, but with an account that is not finally blocked may pick up and finish their already assigned delivery. When blocking is requested, this is limited to completion under Q7 and does not retain customer actions. A suspended restaurant does not block an eligible courier's claiming, pickup, or delivery of an already accepted order. Under concurrency, only one eligible command succeeds; claiming/release/pickup and histories are consistent. When blocking is requested, new orders/acceptances/claims are prohibited immediately. The owner finishes only already accepted orders through “Готова за вземане”, and the courier finishes the already assigned delivery. After completion, the account is fully blocked and its active sessions are terminated; without current work, this happens immediately. Requested blocking and a finally blocked account are distinct states. IsBlockPending for the request and IsActive for final blocking are approved; atomic checks follow the [target model](database-target-model.md) and the separate technical design. For an order not received after pickup, the courier contacts Admin by phone and does not mark it “Неуспешна” themselves. Successful delivery is confirmed only by the assigned courier. No ticket system or chat. A courier cannot claim or deliver their own order: it is not returned among their available deliveries, and direct claiming is refused on the server — resolved Q2.

## Payment and history

Payment is cash only. The amount comes from the confirmed order and is not edited by the courier. On successful delivery, only the assigned courier confirms “Доставена” and “Платена” in one action; the money collector and time are recorded. Admin has no action to complete it as “Доставена”. When the customer does not receive the order after pickup, Admin marks it “Неуспешна” through the administrative panel, mandatorily records the reason, and accounts for whether money was collected; previously recorded collection is not erased. No financial settlement with restaurants/couriers; the fee is not automatic courier compensation.

History retains: for the order — status, actor, time, and required reason; for the delivery — assignments, releases, pickup, and completion with actor/time; for the payment — whether money was collected, by whom, and when. Related changes are saved together. Customer, owner, and courier follow their pages by reloading.

**Acceptance PAYMENT-HISTORY:** only the assigned courier confirms successful delivery and payment; Admin has no action for “Доставена”; for an order not received after pickup, Admin records “Неуспешна” through the administrative panel with a mandatory reason and an account of whether money was collected; no delivered but unpaid order remains after partial failure; a repeated command does not collect/record payment a second time; previously recorded collection is preserved; a courier without a finally blocked account may complete the already assigned delivery with payment despite professional suspension or restaurant suspension; each participant sees only permitted history; no separate notifications or status emails.

## Administrator, suspension, and blocking

Admin reviews users, restaurants, couriers, and orders; approves/rejects with a reason; blocks and restores accounts; suspends restaurants/couriers; resolves problem orders and accounts for payment. If the customer does not receive the order after pickup from the restaurant, the courier contacts Admin by phone, and Admin marks it “Неуспешна” through the administrative panel with a mandatory reason and an account of whether money was collected. Previously recorded collection is not erased. Admin has no action to complete it as “Доставена” — successful delivery is confirmed by the assigned courier. “Проблем” describes a situation, not a separate status; no ticket system or chat. Admin does not see passwords, arbitrarily change quantities/amounts, or delete completed history.

When blocking is requested, new orders/acceptances/claims are prohibited immediately. The owner finishes only already accepted orders through “Готова за вземане”, and the courier finishes the already assigned delivery. After completion, the account is fully blocked and its active sessions are terminated; without current work, this happens immediately. Requested blocking and a finally blocked account are distinct states. IsBlockPending for the request and IsActive for final blocking are approved; atomic checks follow the [target model](database-target-model.md) and the separate technical design.

Administrative suspension of professional activity is distinct from account blocking and the owner's temporary stopping of new orders:

- With only professional courier suspension and an active account without a blocking request, the courier does not claim new deliveries but finishes the already assigned one and retains customer rights.
- With only professional restaurant suspension, the restaurant is hidden and accepts no new orders; the owner with an active account without a blocking request finishes already accepted orders through “Готова за вземане” and retains customer rights.
- Restaurant suspension does not block an eligible courier's claiming, pickup, or delivery of already accepted orders.

Current orders/deliveries are not automatically deleted or canceled. Eligibility is checked on the server for the specific action, including ownership and account state. A general activity check is not used to prohibit permitted completion solely because of professional suspension. When blocking is requested, permitted completion under Q7 applies, after which all protected rights and sessions are terminated. This does not change the agreed “В доставка → Неуспешна” transition for an order not received after pickup, with a mandatory reason and payment accounting, or the prohibition on Admin setting “Доставена”.

**Acceptance ADMIN:** a public user has no administrative access; requested blocking immediately prohibits new work and permits only completion under Q7; final blocking and termination of active sessions occur afterwards, or immediately without current work. With only professional suspension and an active account without a blocking request, Customer rights and the described completion remain: the owner reaches “Готова за вземане”, the assigned courier finishes the delivery, and an eligible courier may claim an already accepted order from a suspended restaurant. New orders for a suspended restaurant and new claims by a suspended courier are refused. For an order not received after pickup, Admin sets “Неуспешна” through the administrative panel; a missing reason or account of whether money was collected is refused. Previously recorded money collection is not erased. Admin has no action for “Доставена”; it is only for the assigned courier on successful delivery. “Проблем” is not a status and does not introduce a ticket system or chat. No automatic cancellation/deletion.

## Remaining clarification for unaccepted orders

Behavior for an already submitted but unaccepted “Нова” order when the restaurant is administratively suspended or blocking of the owner is requested/finalized is not yet agreed. Permitted completion under Q7 covers only already accepted orders. No new acceptance/rejection right for a suspended or blocked owner, automatic cancellation, new status, or additional Admin action is assumed. An eligible customer's existing right to cancel their own “Нова” order remains. The clarification is resolved before implementation and acceptance of suspension/blocking with current orders; this documentation does not choose a solution.

## Deletion and history protection

- A dish that has never been ordered may be deleted; an ordered dish is deactivated.
- Only an empty category is deleted.
- Restaurants and users are deactivated.
- Orders, deliveries, and payments are not deleted through the application.
- An address belonging to the user may be removed because Order retains a snapshot.
- Temporary cart relationships are handled explicitly without damaging history.

**Acceptance DELETE:** refusal for other users' data and a used category/historical record; a deactivated ordered dish preserves old orders; removing an address does not change the snapshot; cart references do not cause cascading loss of orders. Exact rules for existing data during simplification are resolved before migration.

## Approved fields and constraints — Q4

| Form | Approved rule |
| --- | --- |
| Registration | First and last name: 2–50 characters each; valid unique email up to 254 characters; password 8–100 characters with an uppercase letter, lowercase letter, and digit; matching password confirmation. |
| Phone number | Required for applications and ordering; 7–15 digits. An initial plus, spaces, and hyphens are permitted; the count is of digits. |
| Customer address | Area from the list and street with number 5–200 characters; entrance, floor, and apartment are optional, up to 20 characters each; instructions up to 500 characters. |
| Restaurant | Required name 2–100, description 10–1000 characters, area, address, and phone number; image URL is optional. |
| Category | Required name 2–50 characters; no duplicates within the same restaurant. |
| Dish | Required name 2–100, description 5–1000, text quantity 1–50 characters, category, and price 0,01–999,99 EUR with up to two decimal places. |
| Dish image | Optional URL up to 2048 characters; a standard image is shown when absent. |
| Delivery | Restaurant fee 0–99,99 EUR with up to two decimal places and at least one covered area. |
| Courier application | Required phone number, vehicle from a list, and at least one covered area. The exact list values are not changed by assumption. |
| Order | Own saved address or one-time delivery address and phone number; optional note up to 500 characters; integer quantity per line item 1–99. |
| Reasons | Reason for rejection, cancellation, release, or failure: required, 3–500 characters. |

Leading and trailing spaces in text fields are removed; spaces alone do not constitute a filled value. Passwords are not changed by trim. Rules are checked on the server. This list does not authorize silently assigning constraints to unspecified fields; the target structure is in [database-target-model.md](database-target-model.md), and the exact migration design is reviewed separately.

## Status of product decisions

| Code | Decision or open question | Application / dependency |
| --- | --- | --- |
| Q1 | Resolved: the owner may order from their own restaurant as Customer. | Normal checkout and ownership checks remain. |
| Q2 | Resolved: a courier cannot claim or deliver their own order. | Filtering available deliveries and server refusal of a direct request. |
| Q3 | Resolved: Admin has only Admin; no other roles or applications. | Provisioning, applications, and server checks for combinations. |
| Q4 | Resolved for the approved list of fields and constraints in the preceding section. | Approved fields take precedence; unspecified technical constraints and legacy mappings are described in the separate migration design. |
| Q5 | Resolved: allergens are text in the description; no separate allergen tables in the target model. | Retention/transfer of existing data is approved before physical removal. |
| Q6 | Resolved: 21 business + 7 Identity tables and the approved structural changes. | [Target model](database-target-model.md); legacy data transfer and exact technical design require a separate review before implementation. |
| Q7 | Resolved: new work stops when blocking is requested; current work is finished before final blocking. | The owner reaches Ready; the courier completes the assigned delivery; without current work, blocking is immediate. |

Application publishing and final school checks are planned separately. School requirements are not dropped because of simplification. No decision is silently made on additional unspecified questions or conflicting legacy data, the future plan is not implemented, and the current code is not changed by this specification.
