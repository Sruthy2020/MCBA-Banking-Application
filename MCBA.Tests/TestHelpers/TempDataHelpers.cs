using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace MCBA.Tests.TestHelpers
{
    //simple in-memory tempdata provider for controller tests...
    public sealed class FakeTempDataProvider : ITempDataProvider
    {
        private readonly Dictionary<string, object?> _store = new();

        //load returns a copy so tests don’t mutate internal store...
        public IDictionary<string, object?> LoadTempData(HttpContext context)
            => new Dictionary<string, object?>(_store);

        //save replaces the store with whatever MVC writes...
        public void SaveTempData(HttpContext context, IDictionary<string, object?> values)
        {
            _store.Clear();
            foreach (var kv in values) _store[kv.Key] = kv.Value;
        }
    }

    public static class TempDataHelpers
    {
        //create a TempDataDictionary wired to our fake provider...
        public static ITempDataDictionary CreateTempData(HttpContext http)
            => new TempDataDictionary(http, new FakeTempDataProvider());
    }
}
