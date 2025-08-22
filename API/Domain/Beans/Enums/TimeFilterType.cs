using System.Runtime.Serialization;
using System.ComponentModel.DataAnnotations;

namespace CashCanvas.Core.Beans.Enums
{

    public enum TimeFilterType
    {
        [Display(Name = "All Time")]
        AllTime,

        [Display(Name = "Today")]
        Today,

        [Display(Name = "Yesterday")]
        Yesterday,

        [Display(Name = "Last 3 Days")]
        Last3Days,

        [Display(Name = "Last 7 Days")]
        Last7Days,

        [Display(Name = "Last 15 Days")]
        Last15Days,

        [Display(Name = "This Month")]
        ThisMonth,

        [Display(Name = "Last Month")]
        LastMonth,

        [Display(Name = "Custom Range")]
        Custom
    }
    public static class TimeFilterHelper
    {
        public static DateTime? GetStartDate(TimeFilterType filterType)
        {
            DateTime now = DateTime.UtcNow.Date;

            return filterType switch
            {
                TimeFilterType.Today => now,
                TimeFilterType.Yesterday => now.AddDays(-1),
                TimeFilterType.Last3Days => now.AddDays(-3),
                TimeFilterType.Last7Days => now.AddDays(-7),
                TimeFilterType.Last15Days => now.AddDays(-15),
                TimeFilterType.ThisMonth => new DateTime(now.Year, now.Month, 1),
                TimeFilterType.LastMonth => new DateTime(now.Year, now.Month, 1).AddMonths(-1),
                _ => null
            };
        }
    }

}
