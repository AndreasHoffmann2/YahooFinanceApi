using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Runtime.Serialization;
using System.Security.Cryptography.X509Certificates;

namespace YahooFinanceApi
{
    internal static class DataConvertors
    {
        internal static bool IgnoreEmptyRows;

        internal static List<Candle> ToCandle(dynamic data, TimeZoneInfo timeZone)
        {
            List<object> timestamps = data.timestamp;
            DateTime[] dates = timestamps.Select(x => x.ToDateTime(timeZone).Date).ToArray();
            IDictionary<string, object> indicators = data.indicators;
            IDictionary<string, object> values = data.indicators.quote[0];

            if (indicators.ContainsKey("adjclose"))
                values["adjclose"] = data.indicators.adjclose[0].adjclose;

            var ticks = new List<Candle>();

            for (int i = 0; i < dates.Length; i++)
            {
                var slice = new Dictionary<string, object>();
                foreach (KeyValuePair<string, object> pair in values)
                {
                    List<object> ts = (List<object>)pair.Value;
                    slice.Add(pair.Key, ts[i]);
                }
                ticks.Add(CreateCandle(dates[i], slice));
            }

            return ticks;

            Candle CreateCandle(DateTime date, IDictionary<string, object> row)
            {
                var candle = new Candle {
                    DateTime = date,
                    Open = row.GetValueOrDefault("open").YahooFloatToDecimal(),
                    High = row.GetValueOrDefault("high").YahooFloatToDecimal(),
                    Low = row.GetValueOrDefault("low").YahooFloatToDecimal(),
                    Close = row.GetValueOrDefault("close").YahooFloatToDecimal(),
                    AdjustedClose = row.GetValueOrDefault("adjclose").YahooFloatToDecimal(),
                    Volume = row.GetValueOrDefault("volume").ToInt64()
                };

                if (IgnoreEmptyRows &&
                    candle.Open == 0 && candle.High == 0 && candle.Low == 0 && candle.Close == 0 &&
                    candle.AdjustedClose == 0 && candle.Volume == 0)
                    return null;

                return candle;
            }
        }

        internal static List<DividendTick> ToDividendTick(dynamic data, TimeZoneInfo timeZone)
        {
            IDictionary<string, object> expandoObject = data;

            if (!expandoObject.ContainsKey("events"))
                return new List<DividendTick>();

            IDictionary<string, dynamic> dvdObj = data.events.dividends;
            var dividends = dvdObj.Values.Select(x => new DividendTick(ToDateTime(x.date, timeZone), ToDecimal(x.amount))).ToList();

            if (IgnoreEmptyRows)
                dividends = dividends.Where(x => x.Dividend > 0).ToList();

            return dividends;
        }

        internal static List<SplitTick> ToSplitTick(dynamic data, TimeZoneInfo timeZone)
        {
            if (((IDictionary<String, object>)data).ContainsKey("events"))
            {
                IDictionary<string, dynamic> splitsObj = data.events.splits;
                var splits = splitsObj.Values.Select(x => new SplitTick(ToDateTime(x.date, timeZone), ToDecimal(x.denominator), ToDecimal(x.numerator))).ToList();

                if (IgnoreEmptyRows)
                    splits = splits.Where(x => x.BeforeSplit > 0 && x.AfterSplit > 0).ToList();

                return splits;
            }
            else
            {
                return new List<SplitTick>();
            }
        }

        internal static ChartMetaData ToChartMetaData(dynamic data, TimeZoneInfo timeZoneInfo)
        {
            dynamic meta = data.meta;
            //Buffer the fields in variables in order to the make debugging easier.
            string currency = meta.currency;
            string symbol = meta.symbol;
            string exchangeName = meta.exchangeName;
            string fullExchangeName = meta.fullExchangeName;
            string instrumentType = meta.instrumentType;
            DateTime firstTradeDate = ToDateTime(meta.firstTradeDate, timeZoneInfo);
            bool hasPrePostMarketData = meta.hasPrePostMarketData;
            long gmtOffset = meta.gmtoffset;
            string timeZone = meta.timezone;
            string exchangeTimezoneName = meta.exchangeTimezoneName;
            string longName = meta.longName;
            string shortName = meta.shortName;

            return new ChartMetaData() {
                Currency = currency,
                Symbol = symbol,
                ExchangeName = exchangeName,
                FullExchangeName = fullExchangeName,
                InstrumentType = instrumentType,
                FirstTradeDate = firstTradeDate,
                HasPrePostMarketData = hasPrePostMarketData,
                GmtOffset = gmtOffset,
                Timezone = timeZone,
                ExchangeTimezoneName = exchangeTimezoneName,
                LongName = longName,
                ShortName = shortName,
            };
        }

        private static DateTime ToDateTime(this object obj, TimeZoneInfo timeZone)
        {
            if (obj is long lng)
            {
                return TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.FromUnixTimeSeconds(lng).DateTime, timeZone);
            }

            throw new Exception($"Could not convert '{obj}' to DateTime.");
        }

        private static Decimal ToDecimal(this object obj)
        {
            return Convert.ToDecimal(obj);
        }
        private static Decimal YahooFloatToDecimal(this object obj)
        {
            //Yahoo seems to store some values as floats (single precision) internally.
            //e.g. 145.138f is delivered as 145.138000488281 via the JSON-API.
            //The conversion from float to decimal is smart enough to fix this issue.
            if (obj is double d)
            {
                return (decimal)(float)d;
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(obj), "The argument must be a double.");
            }
        }

        private static Int64 ToInt64(this object obj)
        {
            return Convert.ToInt64(obj);
        }
    }
}
