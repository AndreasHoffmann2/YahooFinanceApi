using System;
using System.Runtime.Serialization;

namespace YahooFinanceApi
{
    [Flags]
    public enum ShowOption
    {
        [EnumMember(Value = "history")]
        History = 1,

        [EnumMember(Value = "div")]
        Dividend = 2,

        [EnumMember(Value = "split")]
        Split = 4,
        All = 7,
    }
}
