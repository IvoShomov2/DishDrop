namespace DishDrop.Data
{
    /// <summary>Persisted lengths, SQL types and constraint expressions. Changes require a schema review.</summary>
    public static class DataConstants
    {
        public static class Identity
        {
            public const int UserIdMaxLength = 450;
            public const int LoginProviderMaxLength = 128;
            public const int ProviderKeyMaxLength = 128;
            public const int TokenNameMaxLength = 128;
        }

        public static class Money
        {
            public const int Precision = 18;
            public const int Scale = 2;
            public const string SqlType = "decimal(18,2)";
        }

        public static class ApplicationUser
        {
            public const int FirstNameMaxLength = 50;
            public const int LastNameMaxLength = 50;
            public const string NonemptyEmailFilter = "[NormalizedEmail] IS NOT NULL AND [NormalizedEmail] <> N''";
        }

        public static class CartItem
        {
            public const string QuantityCheckSql = "[Quantity] BETWEEN 1 AND 99";
        }

        public static class CourierApprovalHistory
        {
            public const int ReasonMaxLength = 1000;
            public const string FromStatusCheckSql = "[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2";
            public const string ToStatusCheckSql = "[ToStatus] BETWEEN 0 AND 2";
        }

        public static class CourierProfile
        {
            public const string ApprovalStatusCheckSql = "[ApprovalStatus] BETWEEN 0 AND 2";
            public const string VehicleTypeCheckSql = "[VehicleType] BETWEEN 0 AND 2";
        }

        public static class CustomerAddress
        {
            public const int StreetAddressMaxLength = 200;
            public const int EntranceMaxLength = 20;
            public const int FloorMaxLength = 20;
            public const int ApartmentMaxLength = 20;
            public const int DeliveryInstructionsMaxLength = 500;
        }

        public static class DeliveryArea
        {
            public const int NameMaxLength = 100;
            public const int NormalizedNameMaxLength = 100;
        }

        public static class DeliveryAssignmentHistory
        {
            public const string ReleaseActorCheckSql = "[ReleasedByUserId] IS NULL OR [ReleasedAtUtc] IS NOT NULL";
            public const int ReleaseReasonMaxLength = 1000;
            public const string OpenAssignmentFilter = "[ReleasedAtUtc] IS NULL";
            public const string ReleaseCheckSql = "[ReleasedAtUtc] IS NULL OR [ReleasedAtUtc] >= [AssignedAtUtc]";
        }

        public static class Delivery
        {
            public const string ActiveCourierFilter = "[Status] IN (1, 2)";
            public const string CourierCheckSql = "([Status] = 0 AND [CourierId] IS NULL) OR ([Status] IN (1, 2, 3, 4) AND [CourierId] IS NOT NULL) OR [Status] = 5";
            public const string StatusCheckSql = "[Status] BETWEEN 0 AND 5";
        }

        public static class DeliveryStatusHistory
        {
            public const int ReasonMaxLength = 1000;
            public const string FromStatusCheckSql = "[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 5";
            public const string ToStatusCheckSql = "[ToStatus] BETWEEN 0 AND 5";
        }

        public static class Dish
        {
            public const int PortionTextMaxLength = 50;
            public const string PriceCheckSql = "[Price] BETWEEN 0.01 AND 999.99";
            public const string PortionTextCheckSql = "LEN(LTRIM(RTRIM([PortionText]))) BETWEEN 1 AND 50";
            public const int NameMaxLength = 100;
            public const int DescriptionMaxLength = 1000;
            public const int ImagePathMaxLength = 2048;
        }

        public static class MenuCategory
        {
            public const int NameMaxLength = 50;
            public const int NormalizedNameMaxLength = 50;
        }

        public static class Order
        {
            public const int OrderNumberMaxLength = 40;
            public const int CurrencyCodeMaxLength = 3;
            public const int CustomerNoteMaxLength = 1000;
            public const int CheckoutRequestHashMaxLength = 64;
            public const int RestaurantNameSnapshotMaxLength = 150;
            public const int PickupCitySnapshotMaxLength = 100;
            public const int PickupAddressSnapshotMaxLength = 300;
            public const int PickupPhoneSnapshotMaxLength = 30;
            public const string AmountsCheckSql = "[Subtotal] >= 0 AND [DeliveryFee] >= 0 AND [TotalAmount] = [Subtotal] + [DeliveryFee]";
            public const string CurrencyCheckSql = "LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'";
            public const string HashCheckSql = "LEN([CheckoutRequestHash]) = 64 AND [CheckoutRequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%'";
            public const string StatusCheckSql = "[Status] BETWEEN 0 AND 9";
        }

        public static class OrderDeliveryAddress
        {
            public const int RecipientNameMaxLength = 200;
            public const int PhoneNumberMaxLength = 30;
            public const int CityNameMaxLength = 100;
            public const int AreaNameMaxLength = 100;
            public const int StreetAddressMaxLength = 300;
            public const int BuildingMaxLength = 30;
            public const int EntranceMaxLength = 30;
            public const int FloorMaxLength = 30;
            public const int ApartmentMaxLength = 30;
            public const int DeliveryInstructionsMaxLength = 1000;
        }

        public static class OrderItem
        {
            public const int DishNameMaxLength = 150;
            public const string AmountsCheckSql = "[UnitPrice] > 0 AND [LineTotal] = [UnitPrice] * [Quantity]";
            public const string QuantityCheckSql = "[Quantity] BETWEEN 1 AND 99";
        }

        public static class OrderStatusHistory
        {
            public const int ReasonMaxLength = 1000;
            public const string FromStatusCheckSql = "[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 9";
            public const string ToStatusCheckSql = "[ToStatus] BETWEEN 0 AND 9";
        }

        public static class Payment
        {
            public const int CurrencyCodeMaxLength = 3;
            public const string AmountCheckSql = "[Amount] >= 0";
            public const string CurrencyCheckSql = "LEN([CurrencyCode]) = 3 AND [CurrencyCode] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z]%'";
            public const string MethodCheckSql = "[Method] BETWEEN 0 AND 0";
            public const string StatusCheckSql = "[Status] BETWEEN 0 AND 3";
        }

        public static class RestaurantApprovalHistory
        {
            public const int ReasonMaxLength = 1000;
            public const string FromStatusCheckSql = "[FromStatus] IS NULL OR [FromStatus] BETWEEN 0 AND 2";
            public const string ToStatusCheckSql = "[ToStatus] BETWEEN 0 AND 2";
        }

        public static class Restaurant
        {
            public const int NameMaxLength = 100;
            public const int SlugMaxLength = 180;
            public const int DescriptionMaxLength = 1000;
            public const int AddressMaxLength = 300;
            public const int PhoneNumberMaxLength = 30;
            public const int ImagePathMaxLength = 500;
            public const string DeliveryFeeCheckSql = "[DeliveryFee] BETWEEN 0 AND 99.99";
            public const string ApprovalStatusCheckSql = "[ApprovalStatus] BETWEEN 0 AND 2";
        }

        public static class RestaurantWorkingPeriod
        {
            public const string PeriodCheckSql = "[ClosesAt] > [OpensAt]";
            public const string DayOfWeekCheckSql = "[DayOfWeek] BETWEEN 0 AND 6";
        }

    }
}
