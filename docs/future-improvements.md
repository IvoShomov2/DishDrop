# Future enhancements

Source: `DishDrop_Badeshto_Nadgrazhdane.docx`, decisions dated 16.11.2026. The initial version is defined in [project-specification.md](project-specification.md). These capabilities **are not mandatory tasks for the initial version**, and each requires a separate decision and assignment. Existing tables for them do not mean the features are implemented or approved for retention in the initial model.

## Restaurants and catalog

- Multiple restaurants per owner: another review of the unique OwnerId, restaurant selection in the panel, and ownership checks.
- Employees with separate accounts and limited permissions: membership and specific rights; a global Restaurant role does not provide access to all restaurants.
- Sizes/variants with separate prices and quantities, option groups, and surcharges: new forms, validation, and snapshots of selections.
- Multiple menus, daily intervals, overnight hours, and holiday exceptions: only when actually needed.
- Image uploads instead of URL only: separate rules for size, format, storage, and permission to change.
- Cuisine/rating filters and richer sorting. The initial version remains limited to name, area, and categories.

## Customer features

- Reviews after a completed order, ratings, an official reply, and moderation.
- Favorite restaurants and conveniences for reordering.
- Separate support with inquiries/messages. Attachments are an additional capability, not an automatic part even of this future support.

## Communication and email

- Actual email confirmation with an Identity token, sending and resending emails.
- An advance plan for old unconfirmed accounts before enabling RequireConfirmedAccount. No bulk EmailConfirmed=true.
- In-site notifications, status emails, and real-time updates, separate from mandatory history and status rules.
- Mobile push and a standalone mobile app are more distant ideas. The responsive browser interface remains the foundation.

## Geography, deliveries, and payments

- Other cities and more precise address coverage with clear city–area relationships and visibility.
- Maps, GPS, geocoding, distances, and estimated arrival.
- Different fees by area/distance, grouping deliveries, and multiple active deliveries per courier. This requires reconsidering the assignment model and protective indexes.
- Online payments through a payment provider: confirmation, failure, repeated notifications, and refunds.
- Tips, promo codes, and financial settlement with restaurants/couriers. DeliveryFee is not automatic courier compensation.

## Traceability and decisions without automatic status

- A general AuditLog may be added after deciding which events to retain, for how long, and for whom. **Order, delivery, and payment history is part of the initial version**, not deferred with AuditLog.
- A minimum order amount is not an initial requirement. Reintroducing it requires a new product decision.
- Under resolved Q5, the initial version includes allergen information as text in the dish description, without separate tables/a selection list. A structured allergen catalog would be a new separate enhancement. Old data is handled only under an approved migration plan.

## Sequence for a separate enhancement

1. First complete the verified main process from registration to a delivered and paid order, with access control and history.
2. Give the enhancement its own description: need, roles, permitted and prohibited actions, acceptance criteria.
3. Assess database/data, services, UI, and tests. Plan the migration before execution.
4. After separate approval, update the specification, plan, DB description, and diagrams, and assign a specific task on a branch.

Neither this document nor the presence of old entities authorizes automatically restoring the complex model or adding tables “just in case.” Publishing, running on another computer, and final school checks remain subject to separate planning under the actual assignment.
