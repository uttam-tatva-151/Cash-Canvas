using CashCanvas.Core.Beans.Enums;

namespace CashCanvas.Common.DateTimeHandler
{
    public class DateIntervalHelper
    {

        /// <summary>
        /// Gets the start and end date of the current billing period for a bill.
        /// </summary>
        /// <param name="frequency">Billing frequency.</param>
        /// <param name="dueDate">Bill's initial due date.</param>
        /// <param name="referenceDate">Reference date to calculate period.</param>
        /// <returns>Tuple of periodStart and periodEnd.</returns>
        public static (DateTime periodStart, DateTime periodEnd) GetCurrentBillingPeriod(BillFrequency frequency, DateTime dueDate, DateTime referenceDate)
        {
            int periodCount = GetPeriodsSinceDueDate(frequency, dueDate, referenceDate);
            DateTime periodStart = GetPeriodStart(frequency, dueDate, periodCount);
            DateTime periodEnd = GetPeriodEnd(periodStart, frequency);
            return (periodStart, periodEnd);
        }

        /// <summary>
        /// Gets the number of periods since the bill's due date up to the reference date.
        /// </summary>
        /// <param name="frequency">Billing frequency.</param>
        /// <param name="dueDate">Bill's initial due date.</param>
        /// <param name="referenceDate">Reference date.</param>
        /// <returns>Number of periods elapsed.</returns>
        public static int GetPeriodsSinceDueDate(BillFrequency frequency, DateTime dueDate, DateTime referenceDate)
        {
            switch (frequency)
            {
                case BillFrequency.Daily:
                    return (referenceDate.Date - dueDate.Date).Days;

                case BillFrequency.Weekly:
                    return (int)((referenceDate.Date - dueDate.Date).TotalDays / 7);

                case BillFrequency.BiWeekly:
                    return (int)((referenceDate.Date - dueDate.Date).TotalDays / 14);

                case BillFrequency.Monthly:
                    int months = ((referenceDate.Year - dueDate.Year) * 12) + (referenceDate.Month - dueDate.Month);
                    if (referenceDate.Day < dueDate.Day)
                        months -= 1;
                    return months;

                case BillFrequency.Quarterly:
                    int totalMonths = ((referenceDate.Year - dueDate.Year) * 12) + (referenceDate.Month - dueDate.Month);
                    return totalMonths / 3;

                case BillFrequency.HalfYearly:
                    int monthsSince = ((referenceDate.Year - dueDate.Year) * 12) + (referenceDate.Month - dueDate.Month);
                    return monthsSince / 6;

                case BillFrequency.Yearly:
                    int years = referenceDate.Year - dueDate.Year;
                    if (referenceDate.Month < dueDate.Month || (referenceDate.Month == dueDate.Month && referenceDate.Day < dueDate.Day))
                        years -= 1;
                    return years;

                default:
                    throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unsupported frequency");
            }
        }

        /// <summary>
        /// Gets the start date of a specific period based on the frequency and period count.
        /// </summary>
        /// <param name="frequency">Billing frequency.</param>
        /// <param name="dueDate">Bill's initial due date.</param>
        /// <param name="periodCount">Number of periods since due date.</param>
        /// <returns>Start date of the period.</returns>
        public static DateTime GetPeriodStart(BillFrequency frequency, DateTime dueDate, int periodCount)
        {
            return frequency switch
            {
                BillFrequency.Daily => dueDate.Date.AddDays(periodCount),
                BillFrequency.Weekly => dueDate.Date.AddDays(periodCount * 7),
                BillFrequency.BiWeekly => dueDate.Date.AddDays(periodCount * 14),
                BillFrequency.Monthly => dueDate.AddMonths(periodCount),
                BillFrequency.Quarterly => dueDate.AddMonths(periodCount * 3),
                BillFrequency.HalfYearly => dueDate.AddMonths(periodCount * 6),
                BillFrequency.Yearly => dueDate.AddYears(periodCount),
                _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unsupported frequency"),
            };
        }

        /// <summary>
        /// Gets the end date of a billing period based on the start date and frequency.
        /// </summary>
        /// <param name="start">Start date of the period.</param>
        /// <param name="frequency">Billing frequency.</param>
        /// <returns>End date of the period.</returns>
        public static DateTime GetPeriodEnd(DateTime start, BillFrequency frequency)
        {
            return frequency switch
            {
                BillFrequency.Daily => start.AddDays(1),
                BillFrequency.Weekly => start.AddDays(7),
                BillFrequency.BiWeekly => start.AddDays(14),
                BillFrequency.Monthly => start.AddMonths(1),
                BillFrequency.Quarterly => start.AddMonths(3),
                BillFrequency.HalfYearly => start.AddMonths(6),
                BillFrequency.Yearly => start.AddYears(1),
                _ => throw new ArgumentOutOfRangeException()
            };
        }


        /// <summary>
        /// Gets the current billing period (start and end) that contains the reference date.
        /// </summary>
        /// <param name="dueDate">Bill's initial due date.</param>
        /// <param name="frequency">Billing frequency.</param>
        /// <param name="now">Reference date.</param>
        /// <returns>Tuple of StartDate and EndDate of the current period.</returns>
        public static (DateTime StartDate, DateTime EndDate) GetCurrentPeriod(DateTime dueDate, BillFrequency frequency, DateTime now)
        {
            DateTime start = dueDate;
            DateTime end = GetPeriodEnd(start, frequency);

            while (end <= now)
            {
                start = end;
                end = GetPeriodEnd(start, frequency);
            }
            return (start, end);
        }



    }
}

