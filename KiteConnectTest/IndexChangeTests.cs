using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using KiteConnect;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KiteConnectTest
{
    [TestClass]
    public class IndexChangeTests
    {
        [TestMethod]
        [DataRow(-125)]
        [DataRow(0)]
        [DataRow(125)]
        public void QuoteAndFullReportTheSameSignedIndexChange(int change)
        {
            var socket = new TestSocket();
            var ticker = new Ticker("key", "token", CustomWebSocket: socket);
            var ticks = new List<Tick>();
            ticker.OnTick += ticks.Add;

            // A quote followed by a full packet for the same index, in paise.
            var frame = new byte[2 + 2 + 28 + 2 + 32];
            BinaryPrimitives.WriteUInt16BigEndian(frame, 2);
            int offset = 2;
            foreach (ushort length in new ushort[] { 28, 32 })
            {
                BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(offset), length);
                offset += 2;
                // Token, last, high, low, open, close, change.
                foreach (int value in new[] { 256265, 10000 + change, 10200, 9800, 10000, 10000, change })
                {
                    BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(offset), value);
                    offset += 4;
                }
            }
            BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(offset), 1700000000);
            socket.Receive(frame);

            Assert.AreEqual(2, ticks.Count);
            Assert.AreEqual(Constants.TickerMode.Quote, ticks[0].Mode);
            Assert.AreEqual(Constants.TickerMode.Full, ticks[1].Mode);
            Assert.AreEqual(change / 100m, ticks[0].Change);
            Assert.AreEqual(ticks[0].Change, ticks[1].Change);
            Assert.AreEqual(Utils.UnixToDateTime(1700000000), ticks[1].Timestamp);
        }

        private class TestSocket : IWebSocket
        {
            public event OnDataHandler OnData;
            public event OnConnectHandler OnConnect { add { } remove { } }
            public event OnCloseHandler OnClose { add { } remove { } }
            public event OnErrorHandler OnError { add { } remove { } }
            public bool IsConnected() => true;
            public void Receive(byte[] frame) => OnData(frame, frame.Length, "Binary");
            public void Connect(string url, Dictionary<string, string> headers = null) { }
            public void Send(string message) { }
            public void Close(bool abort = false) { }
        }
    }
}
