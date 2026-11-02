using System;
using UnityEngine;

namespace MFPS.ULogin
{
    public class JsonULoginStructures
    {

    }

    [Serializable]
    public class CoinPurchaseData
    {
        public string productID;
        public int coins;
        public int coinID;
        public string receipt;
    }

    [Serializable]
    public class PurchaseReceipt
    {
        public string method;
        public string orderid;
        public string transid;

        public PurchaseReceipt(string Method, string OrderId, string TransactionId)
        {
            method = Method;
            orderid = OrderId;
            transid = TransactionId;
        }
    }

    public class ULoginServerTime
    {
        private readonly long serverTime;
        private readonly long localTime;

        public ULoginServerTime(long ServerTime, long LocalTime)
        {
            serverTime = ServerTime;
            localTime = LocalTime;
        }

        public TimeSpan GetTimeDifference(DateTime dateTime)
        {
            return GetDateTime() - dateTime;
        }

        public bool IsTimeValid()
        {
            return serverTime > 0;
        }

        public DateTime GetDateTime()
        {
            if (!IsTimeValid())
            {
                return DateTime.UtcNow;
            }

            float currentServerTime = serverTime + (Time.realtimeSinceStartup - localTime);
            DateTime serverDateTime = DateTimeOffset.FromUnixTimeSeconds((long)currentServerTime).UtcDateTime;
            return serverDateTime;
        }

        public long GetTime()
        {
            if (!IsTimeValid())
            {
                return (long)Time.realtimeSinceStartup;
            }

            return serverTime + (GetLocalTime() - localTime);
        }

        public long GetLocalTime()
        {
            return (long)Time.realtimeSinceStartup;
        }
    }
}