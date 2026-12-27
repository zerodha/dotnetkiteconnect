using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KiteConnect;

namespace KiteConnectTest
{
    [TestClass]
    [DoNotParallelize]
    public class LogWriterTests
    {
        private const string Root = "http://localhost:8080";

        [TestMethod]
        public void KiteUsesCustomWriterForRequestHeadersAndResponse()
        {
            MockServer server = new MockServer(Root + "/");
            try
            {
                server.SetResponse("application/json", File.ReadAllText("responses/profile.json"));
                List<string> logs = new List<string>();
                Kite kite = new Kite("apikey", Root: Root, Debug: true);
                kite.SetLogWriter(logs.Add);

                Profile profile = kite.GetProfile();

                Assert.AreEqual("xxxyyy@gmail.com", profile.Email);
                CollectionAssert.Contains(logs, "DEBUG: GET " + Root + "/user/profile");
                CollectionAssert.Contains(logs, "DEBUG: X-Kite-Version: 3");
                Assert.IsTrue(logs.Exists(message => message.StartsWith("DEBUG: 200 ")));
            }
            finally
            {
                server.Stop();
            }
        }

        [TestMethod]
        public void KiteLogsPostBodyToCustomWriter()
        {
            MockServer server = new MockServer(Root + "/");
            try
            {
                server.SetResponse("application/json", File.ReadAllText("responses/autoslice_response.json"));
                List<string> logs = new List<string>();
                Kite kite = new Kite("apikey", Root: Root);
                kite.SetLogWriter(logs.Add);
                kite.EnableLogging(true);

                kite.PlaceOrder(
                    Exchange: Constants.Exchange.NSE,
                    TradingSymbol: "INFY",
                    TransactionType: Constants.Transaction.Buy,
                    Quantity: 1,
                    Price: 1500,
                    Product: Constants.Product.CNC,
                    OrderType: Constants.OrderType.Limit
                );

                Assert.IsTrue(logs.Exists(message => message.StartsWith("DEBUG: POST ") &&
                    message.Contains("tradingsymbol=INFY")));
                Assert.IsTrue(logs.Exists(message => message.StartsWith("DEBUG: 200 ")));
            }
            finally
            {
                server.Stop();
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void KiteDoesNotLogWhenDisabled(bool debugInitiallyEnabled)
        {
            MockServer server = new MockServer(Root + "/");
            try
            {
                server.SetResponse("application/json", File.ReadAllText("responses/profile.json"));
                List<string> logs = new List<string>();
                Kite kite = new Kite("apikey", Root: Root, Debug: debugInitiallyEnabled);
                kite.SetLogWriter(logs.Add);
                if (debugInitiallyEnabled)
                    kite.EnableLogging(false);

                kite.GetProfile();

                Assert.AreEqual(0, logs.Count);
            }
            finally
            {
                server.Stop();
            }
        }

        [TestMethod]
        public void KiteCanRestoreConsoleWriter()
        {
            MockServer server = new MockServer(Root + "/");
            TextWriter originalWriter = Console.Out;
            using StringWriter output = new StringWriter();
            try
            {
                server.SetResponse("application/json", File.ReadAllText("responses/profile.json"));
                List<string> logs = new List<string>();
                Kite kite = new Kite("apikey", Root: Root, Debug: true);
                kite.SetLogWriter(logs.Add);
                kite.SetLogWriter(null);
                Console.SetOut(output);

                kite.GetProfile();

                Assert.AreEqual(0, logs.Count);
                StringAssert.Contains(output.ToString(), "DEBUG: GET " + Root + "/user/profile");
            }
            finally
            {
                Console.SetOut(originalWriter);
                server.Stop();
            }
        }

        [TestMethod]
        public void TickerUsesCustomWriterAndKeepsDebugDisabledByDefault()
        {
            List<string> logs = new List<string>();
            Ticker ticker = new Ticker("apikey", "access_token", Debug: true);
            ticker.SetLogWriter(logs.Add);
            ticker.Subscribe(new uint[] { 123 });
            ticker.UnSubscribe(new uint[] { 123 });

            Assert.AreEqual(2, logs.Count);
            Assert.AreEqual("{\"a\":\"subscribe\",\"v\":[123]}".Length.ToString(), logs[0]);
            Assert.AreEqual("{\"a\":\"unsubscribe\",\"v\":[123]}", logs[1]);

            Ticker quietTicker = new Ticker("apikey", "access_token");
            quietTicker.SetLogWriter(logs.Add);
            quietTicker.Subscribe(new uint[] { 456 });
            Assert.AreEqual(2, logs.Count);
        }

        [TestMethod]
        public void TickerCanRestoreConsoleWriter()
        {
            List<string> logs = new List<string>();
            Ticker ticker = new Ticker("apikey", "access_token", Debug: true);
            ticker.SetLogWriter(logs.Add);
            ticker.SetLogWriter(null);

            TextWriter originalWriter = Console.Out;
            using StringWriter output = new StringWriter();
            try
            {
                Console.SetOut(output);
                ticker.UnSubscribe(new uint[] { 123 });
                Assert.AreEqual(0, logs.Count);
                StringAssert.Contains(output.ToString(), "{\"a\":\"unsubscribe\",\"v\":[123]}");
            }
            finally
            {
                Console.SetOut(originalWriter);
            }
        }
    }
}
