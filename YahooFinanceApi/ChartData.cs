using System;
using System.Collections.Generic;
using System.Text;

namespace YahooFinanceApi;
public class ChartData
{
    public ChartMetaData MetaData { get; internal set; }
    public List<Candle> Candles { get; internal set; }
    public List<SplitTick> Splits { get; internal set; }
    public List<DividendTick> Dividends { get; internal set; }

}
