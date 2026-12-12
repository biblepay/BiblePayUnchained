using System;
using System.Collections.Generic;
using System.Text;
using System.Data;
using System.Numerics;
using System.Text.RegularExpressions;
using BMSCommon;
using static BMSCommon.Encryption;


namespace BMSCommon.Model
{
    public static class BitcoinSyncModel
    {
        public static string GENESIS_BLOCK = "0354d33c56623d03a48bb21e37d3c0beb4c22c468f1740c01a9428cd5cd5d027";

        public class BlockRequest
        {
            public int BlockNumber { get; set; }
            public BlockRequest()
            {
                BlockNumber = 0;
            }
        }

        public class SidechainBlock
        {

            public List<ChainObject> Transactions = new List<ChainObject>();
            public int Height { get; set; } = 0;
            public DateTime Added { get; set; } = DateTime.MinValue;
            public string LastBlockHash { get; set; } = string.Empty;   
            public string NextBlockHash { get; set;  }   = string.Empty;
            public int Time { get; set; } = 0;
            public string GetHash()
            {
                try
                {
                    if (Time==-1 && Height ==-1)
                    {
                        return BitcoinSyncModel.GENESIS_BLOCK;
                    }
                    string sHash = String.Empty;
                    string sData = String.Empty;

                    StringBuilder combinedHash = new StringBuilder();
                    combinedHash.Append(LastBlockHash);

                    foreach (ChainObject l in Transactions)
                    {
                        if (l != null)
                        {
                            l.Hash = l.GetHash();
                            combinedHash.Append(l.Hash);
                        }
                    }
                    sHash = Encryption.GetSha256HashI(combinedHash.ToStr());
                    return sHash;
                }
                catch(Exception ex)
                {
                    BMSCommon.Common.Log("ChainObject hash::" + ex.Message);
                    return "";
                }
            }
        }

		public class ChainObject
		{

			public string Data { get; set; }
			public int Time { get; set; }
            public int BlockNumber { get; set; }

			public string FullyQualifiedName { get; set; }
			public string BBPAddress { get; set; }
			public string SanctuaryPublicKey { get; set; }
			public string SanctuarySignature { get; set; }
			public short Version { get; set; }
			public DateTime Added { get; set; }
			public string Hash { get; set; }
			public short Sequence { get; set; }
			public string Signature { get; set; }
			public ChainObject()
			{
				Data = String.Empty;
				Hash = String.Empty;
				Added = DateTime.MinValue;
				Sequence = 0;
				Version = 0;
				FullyQualifiedName = String.Empty;
				Signature = String.Empty;
				BBPAddress = String.Empty;
			}
			public string GetHash()
			{
				string sHashWriter = Data + Sequence.ToString() + Time.ToString() + Version.ToString() ;
				string sHash = Encryption.GetSha256HashI(sHashWriter);
				return sHash;
			}

			// What a version 2 sanctuary signature covers: every field that says what the object is and who sent it.
			// (GetHash stays as it is: block hashes are built from it, and changing it would break the links of old blocks.)
			// Fields are '|'-separated so that moving text between neighbouring fields changes the hash.
			public string SigningHash()
			{
				string sWriter = (Data ?? "") + "|" + (FullyQualifiedName ?? "") + "|" + Sequence.ToString() + "|" + Time.ToString()
					+ "|" + Version.ToString() + "|" + (BBPAddress ?? "") + "|" + (SanctuaryPublicKey ?? "");
				return Encryption.GetSha256HashI(sWriter);
			}

			public const string SigV2Prefix = "bbpchain-v2|";

			// The message a version 2 sanctuary signature signs.
			public string SigningMessageV2()
			{
				return SigV2Prefix + SigningHash();
			}
            public string Serialize()
            {
                this.Hash = GetHash();
                return Newtonsoft.Json.JsonConvert.SerializeObject(this);
            }
            public string ReturnCleanSerialized()
            {
                // r=13 (CR),  n=10 (LF)

                string sData = Serialize();
                sData = sData.Replace("\r", "<chr13>");
                sData = sData.Replace("\n", "<chr10>");
                return sData;
            }
            public static string ReturnUnserializedWithCRLF(string sData)
            {
                sData = sData.Replace("<chr13>", "\r");
                sData = sData.Replace("<chr10>", "\n");
                return sData;
            }

        }


        public class BBPSchema
        {
            public string TableName { get; set; }
            public string BBPAddress { get; set; }
            public User User { get; set; }
            public object SampleObject { get; set; }
            public string FullyQualifiedName { get; set; }

            public List<BBPSchemaColumn> SchemaColumns { get; set; }
            public BBPSchema()
            {
                SchemaColumns = new List<BBPSchemaColumn>();
                FullyQualifiedName = String.Empty;
                BBPAddress = String.Empty;
            }

        }
    

	public class BBPSchemaColumn
	{
		public string Name { get; set; }
		public string DataType { get; set; }
		public bool IsPrimaryKey { get; set; }
		public bool NotNull { get; set; }
		public string Caption { get; set; }
		public BBPSchemaColumn()
		{
			Name = String.Empty;
			DataType = String.Empty;
			IsPrimaryKey = false;
			NotNull = false;
			Caption = String.Empty;
		}
	}



	public class BitcoinSyncTransaction
    {
            public string Data;
            public int Time;
            public string BlockHash;
            public int Height;
            public string TXID;
            public int BlockNumber;
            public short Sequence;
            public double Amount;
            public string Amounts;
            public string Recipients;

            public BitcoinSyncTransaction()
            {
                Data = String.Empty;
                BlockHash = String.Empty;
                Amounts = String.Empty; 
                Recipients = String.Empty;
                Sequence = 0;
                Amount = 0;
            }

        }
        public class SupplyType
        {
            public double CirculatingSupply = 0;
            public double TotalSupply = 0;
            public double TotalBurned = 0;
        }



        public struct BalanceUTXO
        {
            public string Address;
            public double Amount;
            //public NBitcoin.Money satoshis;
            public string TXID;
            public string PrevTXID;
            //public NBitcoin.uint256 prevtxid;
            public int index;
            public int Height;
        };
        public struct BalanceUTXO2
        {
            // Native client format
            public string satoshis;
            public string address;
            public int height;
            public int index;
            public int outputIndex;
            public string txid;
        };

        public struct ChainPayment
        {
            public string bbpaddress;
            public double amount;
        }

        public struct SimpleUTXO
        {
            public double nAmount;
            public string TXID;
            public int nOrdinal;
            public int nHeight;
            public string Address;
            public string Ticker;
        };

        public class BitcoinSyncBlock
        {
            // Header
            public long Version;  // 4 byte
            public string PreviousBlockHash; // 32 byte
            public string MerkleRoot;  // Based on Transactions
            public int Time; // 4 bytes
            public double Difficulty;
            public BigInteger Target;
            public Int64 Nonce;
            public string Bits { get; set; } = String.Empty;
            public int ChainLock { get; set; } = 0;
            public int Size { get; set; } = 0;
            // End of Header
            public int BlockNumber;
            public List<BitcoinSyncTransaction> Transactions = new List<BitcoinSyncTransaction>();
            // Memory Only
            public string NextBlockHash;
            public string Hash;
            public bool IsGenesis;
            public int MemoryPoolTransactions;

        }

    }
}

