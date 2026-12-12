using BMSFunctionCommon;
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BBP.ModelNew.Shared
{

    public class ThreadedReply
    {
        public string UserID { get; set; } = String.Empty;
        public string Body { get; set; } = String.Empty;
        public string id { get; set; } = String.Empty;
        public string ParentID { get; set; } = String.Empty;
        public string Subject { get; set; } = String.Empty;
        public string UserName { get; set; } = String.Empty;
        public DateTime Added { get; set; } = DateTime.MinValue;
        public string UserAvatar { get; set; } = String.Empty;
        public string UserNickName { get; set; } = String.Empty;
    }

    public class Topic
    {
        public List<ThreadedReply> Replies { get; set; } = new List<ThreadedReply>();
        public string id { get; set; } = String.Empty;
    }

    public class ExchangeModel
    {
    }

    public class OrderBook
    {
        public List<Order> Buys = new List<Order>();
        public List<Order> Sells = new List<Order>();
        public double Mid { get; set; } = 0;
        public double SquarenessBuy { get; set; } = 0;
        public double SquarenessSell { get; set; } = 0;
    }

    public class OrderBookSmall
    {
        public List<Order> orders = new List<Order>();
        public double BestOffer { get; set; } = 0;
        public double WorstOffer { get; set; } = 0;
        public double TotalAmount { get; set; } = 0;
    }

    public class PriceQuote
    {
        public string Symbol { get; set; } = String.Empty;
        public double Price { get; set; } = 0;
    }
    public class OrderResult
    {
        public string TXID { get; set; } = String.Empty;
        public string TXID2 { get; set; } = String.Empty;   
        public string Error { get; set; } = String.Empty;
        public double Balance { get; set; } = 0;
        public string Address { get; set; } = String.Empty;
        public double Price { get; set; } = 0;
    }

    public class WebSession
    {
        public string SessionID { get; set; } = String.Empty;
        public string ERC20Address { get; set; } = String.Empty;
        public string ERC20Signature { get; set; } = String.Empty;
        public string TempleID { get; set; } = String.Empty;
    }

    public class SendMoneyRequestNative
    {
        public bool TestNet = false;
        public double nAmount = 0;
        public string sToAddress = String.Empty;
        public string sOptPayload = String.Empty;
        public string PrivateKey = String.Empty;
        public string UserID = String.Empty;
        public WebSession Session { get; set; } = new WebSession();
    }

    public class BibleVerse
    {
        public string Book { get; set; } = String.Empty;
        public int Chapter { get; set; } = 0;
        public int VerseNo { get; set; } = 0;
        public string Verse { get; set; } = String.Empty;
    }

    public class Searcher
    {
        public int TokenID { get; set; } = 0;
        public string AssignedTo { get; set; } = String.Empty;
        public string id { get; set; } = String.Empty;
        public string id2 { get; set; } = String.Empty;
        public string RoomName { get; set; } = String.Empty;
        public string UserID { get; set; } = String.Empty;
    }
    public class Order
    {
        public WebSession Session { get; set; } = new WebSession();
        public string Action { get; set; } = String.Empty;
        public string UserID { get; set; } = String.Empty;
        public string SessionID { get; set; } = String.Empty;
        public string Symbol { get; set; } = String.Empty;
        public BigInteger BidAmount { get; set; } = 0;
        public BigInteger Quantity { get; set; } = 0;
        public BigInteger Time { get; set; } = 0;
        public string TXID { get; set; } = String.Empty;

        public string TXID2 { get; set; } = String.Empty;
        public int UseNative { get; set; } = 0;
        public BigInteger Ptr { get; set; } = 0;
        public string ERC20Signature { get; set; } = String.Empty;
        public double Amount { get; set; } = 0;
        public string ToAddress { get; set; } = String.Empty;   
        public double GetBid
        {
            get
            {
                double nBid = BidAmount.ToDouble();
                double nOut = nBid/  10000;
                return nOut;
            }
        }
        public double GetQuantity
        {
            get
            {
                double nQty = Quantity.ToDouble();
                double nOut = nQty / 10000;
                return nOut;
            }
        }
        public double GetTime
        {
            get
            {
                return this.Time.ToDouble();
            }
        }
        public string GetHash()
        {
            string shash = UserID + "_" + Quantity.ToString() + "_" + BidAmount.ToString();
            return shash;
        }


    }
}
