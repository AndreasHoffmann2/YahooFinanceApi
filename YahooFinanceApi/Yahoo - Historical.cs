using Flurl.Http;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace YahooFinanceApi;

public sealed partial class Yahoo
{
    public static CultureInfo Culture = CultureInfo.InvariantCulture;
    public static bool IgnoreEmptyRows { set { DataConvertors.IgnoreEmptyRows = value; } }

    public static async Task<ChartData> GetChartDataAsync(string symbol, ShowOption dataToGet = ShowOption.All, bool readMeta = true, DateTime? startTime = null, DateTime? endTime = null, Period period = Period.Daily, CancellationToken cancellationToken = default)
    {
        await YahooSession.InitAsync(cancellationToken);
        TimeZoneInfo symbolTimeZone = await Cache.GetTimeZone(symbol);

        startTime ??= Helper.Epoch;
        endTime ??= DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        DateTime start = startTime.Value.ToUtcFrom(symbolTimeZone);
        DateTime end = endTime.Value.AddDays(2).ToUtcFrom(symbolTimeZone);

        dynamic json = await GetResponseStreamAsync(symbol, start, end, period, GetShowOptionNames(dataToGet), cancellationToken).ConfigureAwait(false);
        dynamic data = json.chart.result[0];

        var candles = dataToGet.HasFlag(ShowOption.History) ? ((List<Candle>)DataConvertors.ToCandle(data, symbolTimeZone)).Where(x => x != null && x.DateTime <= endTime.Value).ToList() : null;
        var splits = dataToGet.HasFlag(ShowOption.Split) ? ((List<SplitTick>)DataConvertors.ToSplitTick(data, symbolTimeZone)).Where(x => x != null && x.DateTime <= endTime.Value).ToList() : null;
        var dividends = dataToGet.HasFlag(ShowOption.Dividend) ? ((List<DividendTick>)DataConvertors.ToDividendTick(data, symbolTimeZone)).Where(x => x != null && x.DateTime <= endTime.Value).ToList() : null;
        var chartMetaData = readMeta ? DataConvertors.ToChartMetaData(data, symbolTimeZone) : null;
        return new ChartData() {
            MetaData = chartMetaData,
            Candles = candles,
            Splits = splits,
            Dividends = dividends,
        };
    }

    private static string GetShowOptionNames(ShowOption showOption)
    {
        StringBuilder sb = new StringBuilder();
        foreach (var option in new ShowOption[] { ShowOption.Split, ShowOption.Dividend, ShowOption.History })
        {
            if (showOption.HasFlag(option))
            {
                sb.Append(",");
                sb.Append(option.Name());
            }
        }
        if (sb.Length == 0)
        {
            throw new ArgumentException("Please provide a valid value for ShowOption.");
        }
        return sb.ToString().Substring(1);
    }

    public static async Task<IReadOnlyList<Candle>> GetHistoricalAsync(string symbol, DateTime? startTime = null, DateTime? endTime = null, Period period = Period.Daily, CancellationToken token = default)
        => (await GetChartDataAsync(symbol,
            ShowOption.History,
            false,
            startTime,
            endTime,
            period,
            token).ConfigureAwait(false)).Candles;

    public static async Task<IReadOnlyList<DividendTick>> GetDividendsAsync(string symbol, DateTime? startTime = null, DateTime? endTime = null, CancellationToken token = default)
        => (await GetChartDataAsync(symbol,
            ShowOption.Dividend,
            false,
            startTime,
            endTime,
            Period.Daily,
            token).ConfigureAwait(false)).Dividends;

    public static async Task<IReadOnlyList<SplitTick>> GetSplitsAsync(string symbol, DateTime? startTime = null, DateTime? endTime = null, CancellationToken token = default)
        => (await GetChartDataAsync(symbol,
            ShowOption.Split,
            false,
            startTime,
            endTime,
            Period.Daily,
            token).ConfigureAwait(false)).Splits;

    private static async Task<List<T>> GetTicksAsync<T>
    (
        string symbol,
        DateTime? startTime,
        DateTime? endTime,
        Period period,
        ShowOption showOption,
        Func<ExpandoObject, TimeZoneInfo, List<T>> converter,
        CancellationToken token
    )
        where T : ITick
    {
        await YahooSession.InitAsync(token);
        TimeZoneInfo symbolTimeZone = await Cache.GetTimeZone(symbol);

        startTime ??= Helper.Epoch;
        endTime ??= DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        DateTime start = startTime.Value.ToUtcFrom(symbolTimeZone);
        DateTime end = endTime.Value.AddDays(2).ToUtcFrom(symbolTimeZone);

        dynamic json = await GetResponseStreamAsync(symbol, start, end, period, showOption.Name(), token).ConfigureAwait(false);
        dynamic data = json.chart.result[0];

        List<T> allData = converter(data, symbolTimeZone);
        return allData.Where(x => x != null).Where(x => x.DateTime <= endTime.Value).ToList();
    }

    private static async Task<dynamic> GetResponseStreamAsync(string symbol, DateTime startTime, DateTime endTime, Period period, string events, CancellationToken token)
    {
        bool reset = false;
        while (true)
        {
            try
            {
                return await ChartDataLoader.GetResponseStreamAsync(symbol, startTime, endTime, period, events, token).ConfigureAwait(false);
            }
            catch (FlurlHttpException ex) when (ex.Call.Response?.StatusCode == (int)HttpStatusCode.NotFound)
            {
                throw new Exception($"Invalid ticker or endpoint for symbol '{symbol}'.", ex);
            }
            catch (FlurlHttpException ex) when (ex.Call.Response?.StatusCode == (int)HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("GetResponseStreamAsync: Unauthorized.");

                if (reset)
                    throw;
                reset = true; // try again with a new client
            }
        }
    }
}