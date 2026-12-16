# DishDrop design

## Status and governing documents

This visual-system proposal was prepared on 28.11.2026. Through PR #14, the authentication, restaurant application/Admin review, owner/menu management and address-first public catalog screens use this visual direction. Other screen compositions remain proposals for separately assigned work, not approved or implemented layouts merely because they appear here. The original colors, dimensions and design choices are preserved.

Features, permissions, fields, and constraints are defined by the [specification](project-specification.md), including subsequent decisions Q1–Q7 and the remaining clarification for unaccepted “Нови” orders. This document does not change them. The [architecture](architecture.md) defines code separation; the [development plan](development-plan.md) defines dependencies. The [target model](database-target-model.md) and [database plan](database-change-plan.md) record the implemented structure and historical transfer decisions; [database.md](database.md) and the [ER diagrams](database-diagram.md) describe the current schema. An existing table does not authorize an additional screen. [Deferred features](future-improvements.md) remain outside the initial version.

## Source, adaptation, and attribution

Read on 28.11.2026: [FoodDash Design System by Chef (@chef)](https://designmd.ai/chef/fooddash), version v1, and the supplied [DESIGN.md](https://designmd.ai/api/v1/kits/chef/fooddash/download). The page indicates the MIT license; the [platform terms](https://designmd.ai/terms) leave uploaded systems under the author's chosen license. The source is accessible without installing MCP or libraries.

FoodDash provides the starting point for the light foundation, primary red accent `#DC2626`, rounded components, and consistently proportioned images. Other specific values and compositions here are proposals for DishDrop. The template fonts are replaced; text and prices are larger, and semantic colors and focus are chosen for better readability. Ratings, promotions, real-time tracking, a tap-count limit, or a floating cart are not carried over as mandatory features.

Attribution for the source system: **FoodDash Design System — Chef (@chef), DESIGNmd, v1, MIT**. The downloaded DESIGN.md contains no separate copyright line with year and holder; such values are not invented. Public attribution, links, and the following MIT notice for the foundation used are preserved. It does not declare the entire DishDrop project MIT. Photos, logos, and fonts are not automatically assumed to be covered by the design document's license; no such files have been copied here.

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

## Visual direction and colors

A light page, white cards, clear hierarchy, and food photography. Red emphasizes the main action without large decorative red areas. No dark-mode proposal in this task.

| Role | Value | Use |
| --- | --- | --- |
| Page background | `#F8FAFC` | Overall light background |
| Surface | `#FFFFFF` | Cards, forms, tables |
| Primary text | `#111827` | Headings, prices, entered text |
| Secondary text | `#475569` | Descriptions and helper explanations |
| Decorative border | `#E2E8F0` | Dividers; not a field's only boundary |
| Control border | `#64748B` | Fields, checkbox, and radio in the normal state |
| Primary action | `#DC2626` | White text; hover `#B91C1C`, pressed `#991B1B` |
| Link | `#B91C1C` | Underlined in text; hover `#991B1B` |
| Keyboard focus | `#1D4ED8` | Opaque outer outline |
| Success | `#166534` on `#DCFCE7` | “Доставена”, successful save |
| Warning | `#92400E` on `#FEF3C7` | Preparation, restrictions, price change |
| Error | `#991B1B` on `#FEE2E2` | Errors, “Неуспешна”, rejection |
| Information | `#1E40AF` on `#DBEAFE` | “В доставка”, explanations |
| Neutral state | `#334155` on `#E2E8F0` | “Затворено”, “Отменена”, inactive control |

The proposed target is at least 4,5:1 contrast for ordinary text and 3:1 for visible borders/focus against the adjacent area. The table specifies exact pairs; transparency over a photo does not replace them. Text is placed on an opaque surface. During implementation, every used pair, including hover, is measured again; this document is not an attestation of an application's WCAG compliance.

## Typography, numbers, and images

Proposed font: **Noto Sans**, fallback `Arial, sans-serif`, weights 400, 500, 600, and 700. The [official Google Fonts metadata](https://github.com/google/fonts/blob/main/ofl/notosans/METADATA.pb) lists `cyrillic`, `cyrillic-ext`, and `bg_Cyrl`; this confirms Bulgarian support instead of assuming it from a Latin sample. The [SIL Open Font License 1.1](https://github.com/google/fonts/blob/main/ofl/notosans/OFL.txt) was also checked. Its copyright notice is “Copyright 2022 The Noto Project Authors”. Future distribution of font files preserves its copyright and OFL; this task adds no font files or external loading.

| Element | Size / line height | Weight |
| --- | --- | --- |
| Body text and fields | 16 / 24 px | 400 |
| H1 | 32 / 40 px; on phone 28 / 36 px | 700 |
| H2 | 24 / 32 px | 600 |
| H3 and dish name | 20 / 28 px | 600 |
| Label and button | 16 / 24 px | 600 |
| Helper text and status | 14 / 20 px | 400 / 600 |
| Dish price | 20 / 28 px | 700 |
| Final amount | 24 / 32 px | 700 |

Sizes are implemented with relative units based on 16 px, without prohibiting text enlargement. Prices: `12,50 EUR`, two decimal places, a non-breaking space before the currency, and tabular digits when comparing. No struck-through “old” prices or promotional markings. Quantity, unit price, restaurant fee, and final amount are labeled separately. The order number is copyable text without unnecessary conversion into an image.

Proposed images: restaurant banner 16:9, dish photo 1:1; `object-fit: cover`, radius 16 px for a banner and 12 px for a small photo. The card preserves the space even with a missing/invalid URL. Only permitted photos are used; FoodDash photos are not copied. Meaningful photos have a short description; decorative photos and those duplicating the adjacent name may have empty alt. Allergens remain readable text in the description, without a new icon set or filters.

## Dimensions and responsive layout — proposal

- Spacing scale: 4, 8, 12, 16, 24, 32, 48, and 64 px. Label to field — 8 px; between fields — 24 px; between main sections — 32 px on phone and 48 px on desktop.
- Container: maximum 1200 px, centered. Side margins 16 px below 768 px, 24 px from 768 px, and 32 px from 1024 px. Card padding 16 px on phone and 24 px on desktop; gap between cards 24 px.
- Radii: field/button 12 px, card 16 px, status 999 px. Card shadow `0 2px 8px rgba(15,23,42,0.08)`; border 1 px. A shadow does not replace identification of the control.
- Below 768 px: one column, filters above results, full-width forms and actions. From 768 to 1023 px: two catalog columns if each remains at least 280 px. From 1024 px: three catalog columns; work panels may have 224 px navigation and a flexible-width main area.
- Cart/checkout on desktop: main area and 320 px summary, 32 px gap. On phone: sequential content, summary, action; no mandatory floating button or bottom bar obscuring content.
- Header: guideline 72 px on desktop and minimum 64 px on phone, expanding for long text. Logo/name, catalog, cart, and profile; work panels visible according to permissions. On a narrow screen — a labeled menu button, not a standalone unexplained icon.
- Document and keyboard navigation order follow visual order. At 320 px width and enlarged text, no horizontal scrolling of the whole page; wide tables have a separately labeled scroll area.

These compositions add no new routes or features and are subject to review with actual Bulgarian content.

### Administrative navigation

Admin has separate navigation for administrative functions only. The general customer navigation above does not apply to Admin: no customer cart, checkout, or owner/courier application is shown. Admin does not combine with Customer, Restaurant, or Courier. UI visibility does not replace server-side permission checks according to the [specification](project-specification.md).

## Components and states

### Buttons and links

Minimum target area 44 × 44 px; standard button minimum 48 px high, padding 12 × 20 px, icon–text gap 8 px. Text may wrap on a narrow screen. One clear primary action in a group; names describe the result: “Добави в количката”, “Изпрати поръчката”, “Запази”.

| Type/state | Proposed presentation |
| --- | --- |
| Primary | Red background and white text with normal/hover/pressed colors from the palette |
| Secondary | White, text and 1 px border `#B91C1C`; hover background `#FEF2F2`, pressed `#FEE2E2` |
| Navigation link | Underlined text in content; does not submit a data change |
| Destructive action | Explicit text such as “Изтрий празната категория”, background `#991B1B`, hover `#7F1D1D`; separate from “Запази” |
| Unavailable | Background `#E2E8F0`, text `#475569`, no hover; visible explanation of the reason outside the button |
| Submitting | “Записване…” or “Изпращане…”, same width, and resubmission prohibited until a response; does not prove business idempotency |
| Focus | Outer outline 3 px `#1D4ED8` with a 2 px white offset; not removed on error or pressed |

An icon without text has an accessible name and the same target area. Hover does not carry the only information. Actions ineligible for the role are not offered; a temporarily unavailable eligible action has an explanation. Hiding in UI does not replace the server check.

### Forms and errors

Sign-in, registration, profile, customer addresses, and owner/courier applications use this document's common typography, field, button, error, and responsive-layout rules. Fields, constraints, and permissions follow [project-specification.md](project-specification.md); no new fields or features are added.

A visible label above each field; a placeholder is not a label. Field minimum 48 px high, padding 12 px, radius 12 px, border 1 px `#64748B`; hover border `#334155`. Focus uses the common blue outline. Textarea starts at 120 px high and allows enlargement. Checkbox/radio is 20 px with a total clickable area of at least 44 px and a text label. Required and optional status is explained with text; constraints follow Q4 without new fields or values.

Invalid field: border 2 px `#991B1B`, white background, and a specific message below it, for example “Въведете количество от 1 до 99”. On failed submission, a summary above the form links to invalid fields; focus moves to the summary. Fields are associated with explanations/errors through their accessible descriptions. Safe entered values are retained without returning passwords. A red border alone is not relied on.

Current authentication, application/review and owner-management forms work without custom JavaScript. Errors are rendered after POST in Razor summaries and field messages; native HTML may catch basic errors earlier. These forms do not script focus movement or summary links. The weekly form hides day-off times with CSS and validates working-day times on the server, so hidden values do not block submission. Restaurant image fallback covers absent/invalid URLs only; a valid unreachable external image is not automatically replaced.

Readonly and disabled differ: a readonly value is readable and copyable; disabled has an explanation of why it cannot be edited. Dates and times are clearly labeled; the restaurant schedule follows Europe/Sofia. Technical exceptions or SQL details are not shown to the user.

### Cards and tables

Cards: white background, border, radius 16 px; sequence of photo, name, description, price/fee, text status, action. Long names wrap. The entire card is not made a button with other nested buttons; the name is a link, and adding is a separate button. Hover may strengthen the border without moving content.

Tables: title/description, semantic header cells, text 16 px, padding 12 × 16 px, row minimum 56 px with automatic expansion. Numbers align right, text left; statuses are words. No hiding a reason, amount, or action just to fit the row. Vertical records with named fields are proposed on phone; if comparison requires a table, it remains in its own scroll area. Sorting, filters, or bulk operations are not added without a product agreement.

### Confirmations and feedback

Confirmation is used for the agreed restaurant change in the cart, price/fee change, and significant irreversible actions. Proposal: a separate page or accessible dialog up to 480 px wide, padding 24 px, radius 16 px, a title, specific consequence, “Отказ”, and a named action. On phone, the margin to the edge is 16 px; content may scroll. In a dialog, focus stays inside, Escape cancels, and closing returns focus to the invoking element. A destructive action is not focused by default.

Success and error are messages on the current page, not a new notification system. After saving: “Промените са запазени”. After checkout: order number and a link to it. An error offers a meaningful next action without promising automatic retry. A dynamically appearing message is announced to assistive technologies; the sole report of the result does not disappear after seconds. On conflict: “Данните са променени. Презаредете страницата и проверете текущото състояние.” No false success is shown after losing a delivery-claim race.

## Text statuses

A status has a background, contrasting text 14/20 px, padding 4 × 10 px, and an optional icon that is not the sole indication. These are representations of agreed values, not new transitions.

| Text | Proposed color pair |
| --- | --- |
| Нова, Приета | Information |
| Приготвя се | Warning |
| Готова за вземане | Success |
| В доставка | Information |
| Доставена | Success |
| Отказана, Неуспешна | Error |
| Отменена | Neutral |

“Поета” is an assignment explanation; it does not replace “Готова за вземане” before pickup. “Проблем” is not added as a status. Payment has a separate explicit description, for example “Получени пари: Да/Не”, not just a checkmark. A completed order's color is not proof of payment.

## Address-first home and catalog

The approved functional sequence is in the [specification](project-specification.md#address-first-home-and-customer-journey). Home, a dedicated address-selection page, the restaurant list and the public menu are implemented with Razor/HTML/CSS and no custom JavaScript. The shared header/footer, original food-bowl SVG hero, red actions, rounded cards, neutral missing-image placeholders and responsive layouts use this visual direction. The SVG is original DishDrop artwork; no third-party photographs, Glovo assets or branding were copied. The source attribution and license above remain unchanged. Saved-address management, cart/checkout and courier applications remain future work.

### Home sections and partner entry points

- Header: DishDrop identity, “Вход” and “Регистрация” for visitors, and the existing profile/logout navigation when signed in. Retain the separate Admin navigation; do not show customer/application actions to Admin.
- Main section: H1 “Любимата ти храна, доставена до теб в София.”, a short Sofia restaurant-delivery explanation, and the primary button “Въведи адрес за доставка”. It initiates address selection once that action is implemented; no speculative public-catalog route is claimed to exist.
- “Как работи DishDrop”: concise address/district → restaurant/menu → order explanation. Clearly indicate that cart/checkout/delivery are separate upcoming work until implemented; no false working order button or delivery promise.
- Partner section: distinct restaurant and courier entries. “Кандидатура за ресторант” uses the existing protected `/RestaurantApplications` route for eligible Customers, with sign-in/registration entry for visitors. Existing login and registration routes are `/Identity/Account/Login` and `/Identity/Account/Register`. Courier application is future functionality: show an honest not-yet-available explanation, without a working-looking link to a nonexistent form. Do not duplicate the restaurant form or relax its eligibility checks.

### Address selection and catalog header

Use visible labels “Улица и номер” and “Район”, the approved street/number length, and a required manual district selector populated only from the 24 active Sofia reference districts. Helper text explains that the district is selected manually. Do not present address autocomplete, inferred district, map, GPS, or a request for browser location. Eligible authenticated Customers can now select an owned saved address or use the manual form; anonymous visitors retain manual selection.

Apply the shared field/error/focus rules. Missing street/number, missing/unknown/inactive district, and unavailable district data have specific textual errors; preserve safe input for correction. An empty district list offers an honest explanation, not invented choices. Anonymous browsing selection is not described as a saved account address. The implemented dedicated page at `/Restaurants/Location` uses a POST/antiforgery form. The selection stays in server-side Session for 30 minutes of inactivity, with a non-essential HttpOnly/SameSite=Lax session-ID cookie and HTTPS in real environments. Missing/expired/invalid context returns to this page with an explanation. Owned saved-address cards and explicit save/manage links are implemented; no browser storage, maps or location permissions are introduced.

The catalog header displays the selected street/number and district as readable, wrapping text, with “Промени адреса” as a clearly named action. Location is not conveyed by a pin icon alone. A change requests a new browsing selection without silently clearing the cart or switching its restaurant, and without claiming delivery coverage. Keep the agreed cart-clearing and price/fee confirmations for their respective later workflows. Browse-only location does not imply a complete checkout address.

### Restaurant cards, menus, and accessible states

Restaurant cards use real catalog records and the existing image ratios, card radii, and price formatting. Show name, restaurant image or “Няма снимка” fallback, common delivery fee, and availability in text. Eligibility uses active delivery coverage for the selected district, never merely the physical restaurant district. Closed cards show “Затворено”; paused cards show “Временно не приема поръчки”; both remain browsable under the specification without an enabled ordering promise. Administratively suspended/unapproved restaurants and inactive coverage do not appear as eligible results. An empty result can say “Няма ресторанти, които доставят в избрания район.”, retaining the selected location and an option to change it. Never fill gaps with invented restaurants, sample prices, ratings, or promotions.

The public restaurant menu shows categories, dish name, image/fallback, description with allergen text, portion text, price, and textual availability. Unavailable dishes remain visible with “Неналично” and cannot be added. Do not make login a prerequisite for browsing, add variant/option controls, or expose cart/checkout actions as working before those features are implemented.

On phones below 768 px, propose a single-column home and form, full-width primary action, and a wrapping location header with the change action in normal document order. On larger screens, the home introduction and address action may share a row; retain the existing two-/three-column catalog breakpoints and card minimum width. Do not use a fixed header or floating action that obscures content. At 320 px and 200% text enlargement, long street/district names and availability labels must wrap without whole-page horizontal scrolling. The implemented public pages are checked at desktop and 320 px widths; broader device and assistive-technology testing remains separate.

Use visible labels, semantic headings, meaningful image alternatives, readable fee amounts, and text alongside every availability color. Keep the existing minimum target sizes, contrast pairs, keyboard focus, linked validation summary, and announced success/error guidance. Keyboard users must be able to enter/select the location, correct errors, change it, and reach restaurant/menu links in visual order. Loading/failure must not masquerade as an empty result or a confirmed delivery location; show an honest textual state and preserve safe criteria for correction/retry. These remain acceptance criteria; automated checks and visual inspection do not claim a complete accessibility audit.

### Implemented account and address screens

The profile, password and address pages use white rounded panels, the shared red actions, wrapping account navigation and textual success/error feedback. Email is visibly read-only. Address cards show district, street and optional details, with separate browse/edit/delete actions. Add/edit and explicit delete confirmation remain normal Razor forms. At 320 px, cards/forms become one column and long addresses wrap; desktop uses a profile/sidebar arrangement and a two-column address grid. Empty states offer a real add action and temporary browsing alternative. No custom scripts or scripted focus changes are added.

## Screen guidelines — proposed compositions

| Screen | Content and layout within the specification |
| --- | --- |
| Catalog | Selected street/number and district with a change action in the header, name search, and eligible restaurant cards based on active delivery coverage. Name, photo/fallback, common restaurant fee, and textual availability; no stars, promotions, estimated arrival, or map. |
| Restaurant | Banner, name, description, address, schedule, and common fee; then categories and dishes. Dish card with name, description including allergens as text, text quantity, one price, and adding. No variants, options, minimum order, or photo uploads. |
| Cart | Name of one restaurant, line items, unit price, quantity 1–99, amount, and removal. Visible subtotal, fee, and total. Changing restaurant requires the agreed clearing confirmation; refusal preserves the current contents. |
| Checkout | Own address, phone number, optional note, order summary, and “Плащане в брой”. Changed price/fee is explicitly shown for reconfirmation. No payment card, tip, or promo code is added. |
| My orders and details | Number, time, restaurant, amount, and text status; details contain permitted snapshots, history, and payment. Cancellation only of one's own “Нова” order according to eligibility. Data updates by reloading, without a live map or automatic tracking. |
| Owner | Clearly identified own restaurant, sections for information, schedule/areas/fee, categories/dishes, and orders. Only eligible sequential actions and a field for the mandatory rejection reason are shown. No employees, selection between owned restaurants, or editing submitted amounts/quantities. |
| Courier | Availability/areas, free ready deliveries, the assigned delivery, and own history. Before claiming — only number, restaurant name/address, area, and amount to collect. Customer name, exact address, and phone number are shown after claiming without being present beforehand in hidden details. No own order among eligible deliveries. |
| Current delivery | Ordered addresses and amount to collect; “Взех поръчката”, then explicitly “Доставена и парите са получени” only for the assigned courier. Release with a reason is permitted only before pickup. For an order not received after pickup — an explanation to contact Admin by phone, without a button for declaring failure independently. |
| Admin | Separate administrative navigation for users, applications, restaurants, couriers, and orders. Details show only agreed actions, reasons, and history. For an order not received after pickup: “Отбележи като неуспешна”, mandatory reason, and an account of whether money was collected; previously recorded collection is not erased. No “Доставена” action, chat, tickets, or financial settlement. |

### Suspension and blocking in panels

The text explanations “Професионалната дейност е спряна”, “Заявено блокиране — разрешено е само довършване”, and “Акаунтът е блокиран” are distinct. These are access states, not new order statuses.

With only professional suspension and an active account without a blocking request, customer rights are preserved. A suspended restaurant is hidden and accepts no new orders; the owner finishes accepted orders through “Готова за вземане”. A suspended courier does not claim a new delivery but finishes the assigned one. An eligible courier may claim, pick up, and deliver an already accepted order from a suspended restaurant. The panel does not lock all actions generally solely because of professional suspension.

When blocking is requested, there are no new orders/acceptances/claims or protected customer actions; only agreed completion under Q7 is shown. Afterwards, final blocking and session termination occur; without current work — immediately. A finally blocked account has no protected access. The interface does not add a bypass permission for Admin to deliver instead of the courier.

The remaining clarification for unaccepted “Нови” orders during suspension/blocking is not resolved through design: assumed buttons for automatic cancellation, acceptance, or new administrative transitions are not drawn. Specific controls for this case await the product decision.

## Empty, restricted, and failed states

| Situation | Proposed presentation and permitted action |
| --- | --- |
| No results | “Няма ресторанти за избрания район и име.” Preserved criteria and an option to edit/clear them; restaurants outside coverage are not shown as eligible. |
| Empty cart | “Количката е празна.” Link to the catalog; no active checkout. |
| No orders/deliveries | Brief text in the corresponding panel; no invented records or forced action. |
| Missing or failed image | Standard neutral image of the same size, created/licensed during implementation; text “Няма снимка”, without a broken icon or price displacement. |
| Closed restaurant | Visible with “Затворено” and the available schedule; new checkout is ineligible. No specific delivery time is promised. |
| Temporarily stopped acceptance | Visible with “Временно не приема поръчки” and an explanation next to the unavailable action. An administratively suspended restaurant is hidden from the public catalog. |
| Unavailable dish | Remains visible with “Неналично”, normally readable text, and unavailable adding. If already in the cart, an explanation to remove it before submission; no silent substitution. |
| Success | A message persistently visible in the response with the result and next agreed navigation, for example an order number. No notification center is added. |
| Validation/server error | Specific correctable fields or a clear general message; safe entered data is preserved. “поръчката не е създадена” is not asserted solely because of a missing response; repetition follows the existing no-duplicates agreement. |
| Access refused | Clear message without other users' personal data or offering an ineligible action. |

## Verification and future visual acceptance

The earlier documentation-only update checked status wording, links and whitespace. The profile/address implementation adds isolated HTTP/SQL regression coverage and actual desktop/320 px visual checks with scripts blocked. Those checks do not establish that every future screen or accessibility criterion below is complete. No real Development database was used.

During separately assigned implementation, check: Cyrillic with “Поръчка, Щъркел, ѝ, 12,50 EUR”; actual contrast in all states; keyboard-only operation and visible unobscured focus; announcing errors with assistive technology; layout at 320, 375, 768, 1024, and 1440 px and text enlargement to 200%; long names/addresses, empty data, and broken images; all restrictions on roles, states, and personal data. These remain acceptance checks for the relevant implementation/review; this documentation update does not claim that every criterion has been verified.
