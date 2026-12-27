using System.Globalization;
using System.IO;
using System.Web;
using KiteConnect;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KiteConnectTest
{
    [TestClass]
    [DoNotParallelize]
    public class OrderCultureTests
    {
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void OrderDecimalsUseInvariantCulture(bool modify)
        {
            const string root = "http://localhost:8080";
            var server = new MockServer(root + "/");
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                server.SetResponse("application/json", File.ReadAllText("responses/autoslice_response.json"));
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                var kite = new Kite("apikey", Root: root);

                if (modify)
                    kite.ModifyOrder("123", Price: 1500.25m, TriggerPrice: 1500.15m);
                else
                    kite.PlaceOrder("NSE", "INFY", "BUY", 1, Price: 1500.25m, TriggerPrice: 1500.15m);

                var form = HttpUtility.ParseQueryString(server.LastRequestBody);
                Assert.AreEqual("1500.25", form["price"]);
                Assert.AreEqual("1500.15", form["trigger_price"]);
                Assert.IsNull(form["market_protection"]);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
                server.Stop();
            }
        }
    }
}
