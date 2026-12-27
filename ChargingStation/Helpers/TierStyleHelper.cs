namespace ChargingStation.Helpers
{
    
    public static class TierStyleHelper
    {
        private static readonly string[] Colors =
        {
            "#CD7F32", // 0 - bronze
            "#A9A9A9", // 1 - silver
            "#FFD700", // 2 - gold
            "#00CED1", // 3 - turquoise (platinum)
            "#9B59B6", // 4 - purple
            "#E67E22", // 5 - orange
            "#3498DB", // 6 - blue
            "#2ECC71"  // 7 - green
        };

        private static readonly string[] Icons =
        {
            "bi-shield",
            "bi-award",
            "bi-trophy",
            "bi-gem",
            "bi-star-fill",
            "bi-lightning-fill",
            "bi-fire",
            "bi-gem"
        };

        private static int SafeIndex(int index, int length)
        {
            if (length <= 0) return 0;
            return ((index % length) + length) % length;
        }

        public static string GetColor(int index) => Colors[SafeIndex(index, Colors.Length)];

        public static string GetIcon(int index) => Icons[SafeIndex(index, Icons.Length)];
    }
}