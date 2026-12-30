# DishDrop — Midnight Orange design system

Approved visual direction: 25 December 2026. Replaces the previous light/red direction. This document and the reference images define the visual identity, not additional product requirements or implemented features. This redesign does not authorize implementation of future workflows.

## 1. Governing documents and scope

Read [project specification](project-specification.md), [architecture](architecture.md), [development plan](development-plan.md), [database](database.md), [future improvements](future-improvements.md) and root AGENTS.md. Product requirements, role boundaries, approved Q1–Q7 decisions, validation, security and data integrity prevail over all mockup details. Inspect actual code before deciding which screens exist.

Main includes PR #17 (profile and saved addresses) and PR #18 (Midnight Orange UI Redesign). Registration/login/logout, profile/password, saved addresses, restaurant applications and Admin review, owner restaurant/menu/schedule/coverage, address-first browsing, name search and public menus exist. PR #19 merged the persistent cart in the approved design. PR #20 merged checkout and order creation. PR #21 merged My Orders with customer order history and cancellation. Owner order management is implemented. Courier application/delivery and broader Admin operations are separate future work. The presence of tables, models, mockups or navigation concepts does not mean a workflow is implemented.

Phase A: redesign existing pages only plus reusable styling. Phase B: apply this design when each future feature is independently assigned. No dummy routes, fake analytics, inactive-looking-but-clickable actions, new seed data, schema changes or unsupported filter implementations. Preserve all existing product rules and approved technical trade-offs.

## 2. Visual system

Use a dark, professional food marketplace aesthetic. Avoid neon, gaming effects, strong gradients, heavy shadows and decorative badges. Use photos where meaningful, less imagery in management areas. Use a simple bag outline and DishDrop wordmark following the approved reference; do not copy any unrelated brand.

| Token | Value | Use |
| --- | --- | --- |
| Background | #181B20 | Body, main canvas |
| Surface | #292E36 | Cards, fields, panels |
| Primary | #FF8845 | Main actions, active state, links |
| Primary text | #F4F1EB | Main text |
| Muted text | #9CA3AF | Supporting text |
| Divider | #363C46 | Decorative borders only |
| Control border | #727C8A | Visible normal control boundaries |
| Primary hover | #FFA36E | Hover |
| Primary pressed | #F4772E | Pressed |
| Primary button text | #181B20 | High contrast; not white |
| Focus outline | #FFB27F | Visible 2–3 px outline |
| Success | #86EFAC on #19432B | Successful / open |
| Warning | #FCD34D on #493715 | Pending / preparation |
| Error | #FCA5A5 on #502525 | Errors / rejected / failed |
| Information | #93C5FD on #173452 | Accepted / in delivery |
| Neutral | #D1D5DB on #343B45 | Closed / cancelled |

These colors and hover/focus refinements supplement the approved palette. Verify actual contrast for text (4.5:1 normal) and essential component boundaries/focus (3:1). Color must never be the sole indicator. Use CSS custom properties in one shared stylesheet; do not replicate tokens in individual views.

Typography: Plus Jakarta Sans, weights 400/500/600/700/800, fallback system-ui, Segoe UI, sans-serif. Use a locally available, licensed font and preserve notices if distributed. If obtaining it is not possible, use the fallback without new network dependencies. Preserve Cyrillic readability for user-entered Bulgarian names and addresses. English UI labels, validation messages, empty/error states, status labels and accessibility names; do not translate user-entered data or change culture, database values, enum values, routes or currency semantics. Prices are EUR with two decimals, consistently using the existing culture/format rules; sample $ amounts and US addresses in references are not requirements.

| Element | Typical desktop | Mobile |
| --- | --- | --- |
| Hero H1 | 56–72 px | 36–42 px |
| Page H1 | 32–40 px | 28–32 px |
| Section H2 | 24–28 px | 22–24 px |
| Card H3 | 18–20 px | 18 px |
| Body, fields, buttons | 16 px | 16 px |
| Secondary/status | 14 px | 14 px |
| Line height | 1.4–1.5 | 1.4–1.5 |

Spacing scale 4, 8, 12, 16, 24, 32, 48, 64 px. Buttons/forms radius 12 px; cards 14–16 px. Images use object-fit: cover with a stable aspect ratio (restaurant ~16:9, dish ~1:1); neutral fallback for missing/broken images. Avoid unnecessary icons, decorative text or redundant headings.

## 3. Shared layout and components

- Site header: compact bag logo, Restaurants and role-appropriate management entry points. My restaurant is the owner entry point; Menu and Orders belong in the owner sidebar. Approved owners access their existing application history from that sidebar. Pending-block owners use My restaurant to reach permitted order completion. Eligible Customers have an accessible shopping cart icon with item count and a native details/summary Account dropdown containing My profile, My orders, My addresses and POST Sign out. Admin retains separate administrative navigation, profile and sign out; customer links remain eligibility-dependent. The mobile header keeps the logo and compact icon controls on the first row and wraps primary links below. The account disclosure is keyboard-operable without custom JavaScript. Keep the delivery location and Change action where supported; no placeholder courier links.
- Customer content max-width around 1200–1440 px, 16 px mobile gutters / 24–32 desktop. Catalog grid 1 column below 768 px, 2 from 768 px, 3 from 1024 px when cards fit. Management sidebar about 224–260 px; main area flexible.
- Touch targets at least 44 × 44 px (primary buttons typically 48 px). Primary action orange with dark text; secondary outlined, destructive action distinctly labeled. Focus must be visible and unobscured. Keep semantic buttons/links and POST actions, antiforgery, form binding and validation.
- Forms: clear visible labels, field help when useful, inline error and summary, text confirmation or status. Do not rely on placeholders as labels. Preserve entered safe values, disabled/read-only semantics, and existing confirmation pages. Errors use textual explanations; no silent failure or false success.
- Tables: readable headers, aligned comparable numbers, text statuses, role-authorized actions, horizontal scroll region if necessary or stacked cards on phone. Avoid arbitrary metrics, chart widgets, fictitious data or a notification center.
- Mobile: one column, wrapping header/address, horizontally scrollable category tabs only when implemented, no whole page horizontal scrolling at 320 px. Sticky cart/checkout controls only when workflow exists; reserve bottom padding/safe-area and unobscured focus. Use a simple responsive navigation pattern without introducing a JS framework. Preserve current server-powered forms and no custom JavaScript default; obtain approval for any new behavior requiring it.
- Use real authorized data from models, real routes and permitted actions. No mock data in the runtime. Reference screenshots are visual guidance, not production backgrounds or HTML, and must remain documentation, not wwwroot assets. Use existing original/authorized imagery; only add permitted standalone photo assets, with meaningful alt or empty alt for decorative images, and fallback. Never copy third-party brand assets.

## 4. Phase A — existing screens

| Screen | Visual treatment and scope |
| --- | --- |
| Home | [Home](design/desktop/01-home.png): large two-column hero, “Great food. Delivered.” with orange accent, one clear delivery-location action, the supplied original food photograph, with an inline street/district POST form and a compact eligible saved-address action. Preserve existing address-first sequence and restaurant/courier partner-entry restrictions. Cuisine chips, featured restaurants and preview cards are illustrative; do not create filters, inventory or display ineligible/fake restaurants. If no eligible live data exists, use a real browse call to action or omit the list. Courier application must not look operational until implemented. |
| Address selection | Shared dark form, street and number and manual active Sofia district selector, owned saved-address selection for eligible customers. No autocomplete/geocoding/GPS or inferred district. Preserve anonymous temporary browsing vs saved addresses, session expiry, change action and honest no-district state. |
| Catalog | [Catalog](design/desktop/02-catalog.png): top selected street/district and change action, existing restaurant name search, actual cards with image/fallback, name, common delivery fee, textual availability. Keep existing coverage, approval, activity and schedule rules; closed/paused remain browsable, suspended/unapproved excluded. No cuisine filters, sort options, Pickup, ETA, reviews or offers unless separately implemented and approved. |
| Restaurant menu | [Menu/cart](design/desktop/03-menu-and-cart.png): banner, restaurant name/address/description/schedule/common fee, existing category navigation where possible, dish cards with name, description/allergens, portion text, price and availability. No variant/option controls. Eligible Customers see Add to cart buttons and the live cart panel on desktop, with a View cart link at narrow widths. Unavailable dishes and restaurants have disabled addition controls; anonymous visitors see a sign-in action for available dishes. The cart provides the Proceed to checkout action. |
| Shopping cart | [Menu/cart](design/desktop/03-menu-and-cart.png) and [mobile shopping flow](design/mobile/01-shopping-flow.png): rounded item panel with real dish images/fallback, names, current unit and line prices, labeled +/- quantity and remove controls, current subtotal, delivery fee and total. Desktop summary sits beside item rows; mobile stacks them without page overflow. Show a live eligible Customer cart link/count in the header, explicit destructive clear/replace confirmations, honest empty state and readable availability messages. |
| Restaurant orders | [Owner panel](design/desktop/08-restaurant-owner.png) and [mobile management](design/mobile/03-management.png): Orders in the owner sidebar, separate New/active/history groups with real counts and snapshot totals/statuses, responsive cards, details and permitted preparation actions. Explicit rejection confirmation with reason. No edits to submitted prices/quantities. Preserve suspension and pending/final blocking rules. |
| My orders | [Orders reference](design/desktop/07-orders.png): account navigation, separate active and historical sections, text status badges, original EUR totals and a details action. Show snapshot content and actual status history with UTC timestamps. A separate cancellation confirmation form requests the reason and offers a keep-order action. Controls wrap at phone widths. No GPS, countdown, auto tracking, real-time updates or reorder capability unless separately approved. Use reload as specified. |
| Checkout | [Checkout](design/desktop/04-checkout.png) and [mobile shopping flow](design/mobile/01-shopping-flow.png): owned saved address or inline one-time address (district, street and optional details), unchecked optional save-address checkbox, profile recipient, contact phone, optional delivery note, cash on delivery and current order summary. Responsive two-column desktop and stacked phone layout, explicit changed-price confirmation, protected submission and order-number confirmation. |
| Login/Register | [Auth](design/desktop/05-login-register.png): split photo/form layout, mobile compact photo or omit when space is tight. Keep real Identity fields and validation/return URL, lockout, POST/antiforgery logout and session behavior. Remember me only if already supported and compatible; no social login, email sending/recovery or password-policy changes. |
| Profile/password | [Profile](design/desktop/06-profile-addresses.png): shared account sidebar and dark panels, first/last name editable, email read-only with text/lock, optional validated phone, save. Password change uses existing Identity flow and same form styling. Preserve trim/limits, revalidation, session refresh and account permissions. |
| Saved addresses | Same reference: cards with district/street/optional details, edit, explicit confirmed delete, select for browsing, selected styling only for actual current selection. Add/edit forms use shared components. No invention of a Home/Work label if the model has no such field, and no default-address semantics. |
| Customer restaurant application | Use account-style panels and existing application/resubmission/status/history forms and exact eligibility. No fictional pending approval transitions. |
| Restaurant Owner | [Owner dashboard](design/desktop/08-restaurant-owner.png): sidebar with separate server-rendered pages for Overview, Details, Menu, Opening hours, Delivery areas and Order acceptance. Each settings page has only its matching form, including on validation failure and after a successful save. Keep single own restaurant. Reuse styling for list/create/edit/delete flows. New order counts and tables remain absent until separately implemented; real supported counts may be shown only when useful without new business queries just for decoration. |
| Admin | [Admin](design/desktop/09-admin.png): separate compact admin shell, actual application review/list/detail/history actions, status cards only for real available information. Users/restaurants/couriers/orders/area navigation or counts only when the corresponding management capabilities exist. No customer navigation. |

### Final refinement references and address layout

- [Delivery address](design/refinement/01-delivery-address.png): compact saved-address selection and manual address form; retain explicit Use this address POST actions and honest errors. The future interactive map occupies the left section of the desktop address layout, replacing the former decorative Sofia illustration. The manual delivery address form remains on the right. Until the map is separately implemented, the left section presents the actual saved addresses (or concise delivery guidance), with a responsive two-column structure prepared for a future map. On mobile the current content stacks; manual selection and saved-address actions remain available. No mock map, geolocation, geocoding, map API, autocomplete or map interactions are implemented.
- The owner, account and Admin sidebars use the same active, hover, keyboard focus and disabled presentation. Permitted read-only sections stay navigable; unavailable mutations remain disabled. The profile uses its sidebar for saved addresses and password management without duplicate action cards.
- Missing session selections show neutral delivery-address instructions. A warning is shown when a stored saved address or district is confirmed unavailable. The application cannot distinguish a fully expired session from other missing selection state, so it avoids claiming a previous selection expired. The 30-minute browsing timeout remains in effect.
- Display all EUR prices with two decimal places using the existing Bulgarian numerical culture; form input and binding retain their existing formats. Native controls use the dark color scheme, clear checked/focus states, and matching autofill styling.
- [Owner menu](design/refinement/02-owner-menu.png): compact category groups and dish rows with thumbnails, order, portion, price, activity and availability; explicit edit and destructive confirmation actions.
- [UI components](design/refinement/03-ui-components.png): visible native selects, checkboxes, read-only and invalid states, explicit primary/secondary/destructive actions, text statuses, visible focus, and active navigation.
- The eight supplied standalone photos are retained as optimized JPEGs under `wwwroot/images/editorial/`: Home hero, restaurant partner banner and six editorial cuisine images. The cuisine strip is visual inspiration; it has no filters or fake availability. Auth shares the supplied hero photograph. Restaurant and dish images continue to use actual model data.

## 5. Phase B — future separately assigned features

- Courier: no bespoke approved screenshot yet. Reuse shared management shell, cards, status/history and forms; separately approve exact layout with feature. Before claiming show only order number, restaurant name/address, delivery area, amount; no customer private data in server response. After claim show permitted delivery information. Release only before pickup with reason; only assigned courier confirms successful delivery/payment. Admin handles failed delivery after pickup; no chat, GPS, tickets or settlements.
- Admin: extend separate navigation only when actual admin users, restaurants, couriers, applications and orders workflows are assigned. Keep role boundaries, required reasons, history, suspension vs pending/final blocking, and payment accounting. Never give Admin a Delivered action.
- Unaccepted New orders during suspension/blocking remain an unresolved product question. Do not choose an automatic transition or new eligibility in the redesign.

### Status text (UI labels, not enum changes)

Use actual approved product statuses and localized display labels, not invented mockup shortcuts: New, Accepted, Preparing, Ready for pickup, Out for delivery, Delivered, Rejected, Cancelled, Failed. Claim is an assignment, not a new order status. A problem is not a status. Payment collection is explicit separate information. Pending/Approved/Rejected apply to applications. Open/Closed/Temporarily not accepting orders apply to restaurants. Professional suspension, blocking requested (completion only), and account blocked are distinct and never flattened into one label.

## 6. Mobile reference boards

- [Shopping flow](design/mobile/01-shopping-flow.png): Home, Restaurants, menu, cart, checkout.
- [Account flow](design/mobile/02-account-flow.png): Login, Register, profile, addresses, orders.
- [Management](design/mobile/03-management.png): Restaurant Owner and Admin; convert wide tables into compact stacked cards or an accessible labeled scroll area.

The approved images are composition references. Example restaurants, dates, US phone/address values, $ signs, counts, ETA, stock imagery, category chips and status shortcuts are illustrative and do not supersede this spec. Use the same logo, typography, palette, spacing and component patterns across all screens. Preserve correct real data, eligibility, EUR amounts and Sofia delivery model.

## 7. Empty, restricted and failed states

Show clear states for no eligible results, no active districts, missing photos, closed or paused restaurant, unavailable dish, empty cart, no orders/deliveries (when implemented), invalid or expired selection, access refused, validation and server errors. Keep safe form input and relevant real navigation; do not masquerade a failed load as a successful empty result. Never expose other users' data, add unsupported bypasses or promise ETA. Don't silently replace unavailable items or assert order failure merely on missing response.

## 8. Acceptance and verification

- Inspect the actual repository, current routes and existing tests before edits. Work in a task-specific branch; no commit/push/merge until authorized.
- Build the solution and run non-DB tests; run DB integration tests only with a separately configured disposable test server, never the Development database. Keep tests meaningful; update only genuine changed presentation assertions while retaining security/behavior assertions.
- Verify representative existing screens at 320, 375, 768, 1024 and 1440 px, 200% zoom, keyboard navigation, focus, contrast, long names/addresses, English UI, Bulgarian user-entered content, broken photos, validation errors and empty/role-restricted states. Confirm no working actions for missing features and no horizontal overflow. If visual or SQL checks cannot run, report that explicitly.
- Review diff for incidental changes to business logic, schemas, migrations, data, seeds, authentication, sessions, permissions, concurrency and tests. Do not alter them for a redesign. Report files changed and actual check results. No claim of full accessibility compliance without an audit.

## 9. Historical attribution

The previous light/red foundation adapted FoodDash Design System — Chef (@chef), DESIGNmd v1, MIT. Preserve its attribution and license notice for the retained or adapted foundation; this does not license the entire DishDrop project. See the [source](https://designmd.ai/chef/fooddash) and notice below. The Midnight Orange reference boards were generated specifically for DishDrop; their example imagery/data is not an entitlement to unrelated third-party assets.

### MIT notice for the source system

The permission and warranty disclaimer text is preserved in English according to [MIT License, Open Source Initiative](https://opensource.org/license/mit):

```text
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
```
