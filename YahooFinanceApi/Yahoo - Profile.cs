using Flurl;
using Flurl.Http;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace YahooFinanceApi
{
    public sealed partial class Yahoo
    {

        public static async Task<SecurityProfile> QueryProfileAsync(string symbol, CancellationToken token = default)
        {
            await YahooSession.InitAsync(token);

            var url = $"https://query2.finance.yahoo.com/v10/finance/quoteSummary/{symbol}"
                .SetQueryParam("modules", "assetProfile,convert_dates")
                .SetQueryParam("crumb", YahooSession.Crumb);

            // Invalid symbols as part of a request are ignored by Yahoo.
            // So the number of symbols returned may be less than requested.
            // If there are no valid symbols, an exception is thrown by Flurl.
            // This exception is caught (below) and an empty dictionary is returned.
            // There seems to be no easy way to reliably identify changed symbols.

            dynamic data = null;

            try
            {
                data = await url
                    .WithCookie(YahooSession.Cookie.Name, YahooSession.Cookie.Value)
                    .WithHeader(YahooSession.UserAgentKey, YahooSession.UserAgentValue)
                    .GetAsync(token)
                    .ReceiveJson()
                    .ConfigureAwait(false);
            }
            catch (FlurlHttpException ex)
            {
                if (ex.Call.Response.StatusCode == (int)System.Net.HttpStatusCode.NotFound)
                {
                    return null;
                }
                else
                {
                    throw;
                }
            }

            var response = data.quoteSummary;

            var error = response.error;
            if (error != null)
            {
                throw new InvalidDataException($"An error was returned by Yahoo: {error}");
            }

            var result = response.result[0].assetProfile;
            var pascalDictionary = ((IDictionary<string, dynamic>)result).ToDictionary(x => x.Key.ToPascal(), x => x.Value);


            return new SecurityProfile(pascalDictionary);
        }
        public static async Task<List<SearchDocument>> SearchAsync(string search, int maxResults = 25, CancellationToken token = default)
        {
            await YahooSession.InitAsync(token);

            List<SearchDocument> results = new();
            var resultsPerPage = 25;
            var startAt = 0;
            var continueSearch = true;
            while (continueSearch)
            {

                var url = $"https://query2.finance.yahoo.com/v1/finance/lookup"
                    .SetQueryParam("formatted", "true")
                    .SetQueryParam("lang", "de-DE")
                    .SetQueryParam("region", "DE")
                    .SetQueryParam("query", search)
                    .SetQueryParam("type", "all")
                    .SetQueryParam("count", resultsPerPage)
                    .SetQueryParam("start", startAt)
                    .SetQueryParam("corsDomain", "de.finance.yahoo.com")
                    .SetQueryParam("crumb", YahooSession.Crumb);

                dynamic data = null;

                try
                {
                    data = await url
                        .WithCookie(YahooSession.Cookie.Name, YahooSession.Cookie.Value)
                        .WithHeader(YahooSession.UserAgentKey, YahooSession.UserAgentValue)
                        .GetAsync(token)
                        .ReceiveJson()
                        .ConfigureAwait(false);
                }
                catch (FlurlHttpException ex)
                {
                    if (ex.Call.Response.StatusCode == (int)System.Net.HttpStatusCode.NotFound)
                    {
                        return null;
                    }
                    else
                    {
                        throw;
                    }
                }
                var response = data.finance;
                var error = response.error;
                if (error != null)
                {
                    throw new InvalidDataException($"An error was returned by Yahoo: {error}");
                }
                var result = response.result[0];
                var documents = result.documents;
                for (var i = 0; i < documents.Count; i++)
                {
                    var document = documents[i];
                    var pascalDictionary = ((IDictionary<string, dynamic>)document).ToDictionary(x => x.Key.ToPascal(), x => x.Value);
                    results.Add(new SearchDocument(pascalDictionary));
                }
                continueSearch = documents.Count == resultsPerPage && results.Count < maxResults;
                startAt += resultsPerPage;
            }
            return results;
        }
    }
}
