using System;
using System.Collections.Generic;
using System.Text;

namespace YahooFinanceApi;
public class ChartMetaData
{
    //I focused on the static meta-information.
    //There are some more fields in the orginal json that contain current market-data. I did not parse these, because that is what the other information is there for.
    //FYI: One meta-object for HAEK.HM: "meta":{"currency":"EUR","symbol":"HAEK.HM","exchangeName":"HAM","fullExchangeName":"Hamburg","instrumentType":"EQUITY","firstTradeDate":1156140000,"regularMarketTime":1731668358,"hasPrePostMarketData":false,"gmtoffset":3600,"timezone":"CET","exchangeTimezoneName":"Europe/Berlin","regularMarketPrice":12.2,"fiftyTwoWeekHigh":27.8,"fiftyTwoWeekLow":12.0,"regularMarketDayHigh":13.0,"regularMarketDayLow":12.0,"regularMarketVolume":1200,"longName":"HAEMATO AG","shortName":"HAEMATO AG                    I","chartPreviousClose":52.6,"priceHint":2,"currentTradingPeriod":{"pre":{"timezone":"CET","start":1731654000,"end":1731654000,"gmtoffset":3600},"regular":{"timezone":"CET","start":1731654000,"end":1731704400,"gmtoffset":3600},"post":{"timezone":"CET","start":1731704400,"end":1731704400,"gmtoffset":3600}},"dataGranularity":"1d","range":"","validRanges":["1d","5d","1mo","3mo","6mo","1y","2y","5y","10y","ytd","max"]}
    public string Currency { get; internal set; }
    public string Symbol { get; internal set; }
    public string ExchangeName { get; internal set; }
    public string FullExchangeName { get; internal set; }
    public string InstrumentType { get; internal set; }
    public DateTime FirstTradeDate { get; internal set; }
    public bool HasPrePostMarketData { get; internal set; }
    public long GmtOffset { get; internal set; }
    public string Timezone { get; internal set; }
    public string ExchangeTimezoneName { get; internal set; }
    public string LongName { get; internal set; }
    public string ShortName { get; internal set; }
}
