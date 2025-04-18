using System;
using System.Collections.Generic;
using System.Text;

namespace YahooFinanceApi;

public class SearchDocument {
    public IReadOnlyDictionary<string, dynamic> Fields { get; private set; }

    internal SearchDocument(IReadOnlyDictionary<string, dynamic> fields) => Fields = fields;

    public dynamic this[string fieldName] => Fields[fieldName];
    public dynamic this[SearchDocumentFields field] => Fields[field.ToString()];

    //Yahoo seems to store the numbers as floats
    //e.g. I received the RegularMarketPrice for Amazon containing "187.8300018310547". Converting the decimal 187.83 to float, yields exactly this result (https://www.h-schmidt.net/FloatConverter/IEEE754.html).

    public string IndustryLink => this[SearchDocumentFields.IndustryLink];
    public string IndustryName => this[SearchDocumentFields.IndustryName];
    public string Symbol => this[SearchDocumentFields.Symbol];
    public float RegularMarketPercentChange => (float)this[SearchDocumentFields.RegularMarketPercentChange].raw; //max: 100
    public float RegularMarketChange => (float)this[SearchDocumentFields.RegularMarketChange].raw; //max: 100
    public string Exchange => this[SearchDocumentFields.Exchange];
    public string ShortName => this[SearchDocumentFields.ShortName];
    public string QuoteType => this[SearchDocumentFields.QuoteType];
    public float RegularMarketPrice => (float)this[SearchDocumentFields.RegularMarketPrice].raw;
}

