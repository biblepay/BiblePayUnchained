using BBPAPI;
using BMSCommon.Model;
using Microsoft.AspNetCore.Http.HttpResults;
using NBitcoin;
using Org.BouncyCastle.Cms;
using System.Data.SqlClient;
using System.Transactions;
using static BMSCommon.Model.BitcoinSyncModel;

namespace BBP.CORE.API.Database
{
    public class CoreBlockSync
    {
        // Syncs BBP Core.
        public static void Syncer(object oTestNet)
        {
            bool fTestNet = (bool)oTestNet;

            int iSyncBlock = GetDbHeight();
            int iOldSyncHeight = 0;
            while (true)
            {
                try
                {
                    iOldSyncHeight = iSyncBlock;
                    int iCoreHeight = WebRPC.GetHeight(fTestNet);
                    if (iCoreHeight > iSyncBlock)
                    {
                        string sCurHash = WebRPC.GetBlockHash(fTestNet, iSyncBlock);

                        BitcoinSyncBlock b = WebRPC.GetBlock(fTestNet, sCurHash);
                        if (b != null)
                        {
                            InsertBlock(b);
                            InsertTransactions(b);
                            iSyncBlock++;
                        }
                    }
                    else
                    {
                        System.Threading.Thread.Sleep(30000);
                    }
                    if (iOldSyncHeight == iSyncBlock)
                    {
                        System.Threading.Thread.Sleep(5000);
                    }
                }
                catch(Exception ex)
                {
                    BMSCommon.Common.Log(ex.Message);
                }
            }
        }
        private static int GetDbHeight()
        {
            string sql = "Select max(BlockNumber) height from CoreBlock;";
            SqlCommand s = new SqlCommand(sql);
            int nHeight = (int)SQLDatabase0.GetScalarDouble(s, "height");
            return nHeight;
        }

        public static void InsertBlock(BitcoinSyncBlock b)
        {
            string s = "Delete from Coreblock where blocknumber=@bnum;Insert into CoreBlock (Version,PreviousBlockHash,MerkleRoot,Time,Target,Nonce,BlockNumber,NextBlockHash,Hash,size,bits,chainlock,difficulty) values "
                + " (@ver,@pbh,@mr,@time,@targ,@nonce,@bnum,@nbh,@hash,@size,@bits,@chainlock,@diff);";
            SqlCommand c = new SqlCommand(s);
            if (b.Hash.Length < 32)
            {
                return;
            }
            c.Parameters.AddWithValue("@ver", b.Version);
            if (b.PreviousBlockHash == null)
            {
                b.PreviousBlockHash = String.Empty;
            }
            c.Parameters.AddWithValue("@pbh", b.PreviousBlockHash);
            c.Parameters.AddWithValue("@mr", b.MerkleRoot);
            c.Parameters.AddWithValue("@time", b.Time);
            c.Parameters.AddWithValue("@targ", b.Target.ToString());
            c.Parameters.AddWithValue("@nonce", b.Nonce);
            c.Parameters.AddWithValue("@bnum", b.BlockNumber);
            c.Parameters.AddWithValue("@nbh", b.NextBlockHash);
            c.Parameters.AddWithValue("@hash", b.Hash);

            c.Parameters.AddWithValue("@size", b.Size);
            c.Parameters.AddWithValue("@bits", b.Bits);
            c.Parameters.AddWithValue("@chainlock", b.ChainLock);
            c.Parameters.AddWithValue("@diff", b.Difficulty);


            SQLDatabase0.ExecuteNonQuery(c,"");
        }

        public static void InsertTransactions(BitcoinSyncBlock b)
        {
            if (b.Hash.Length < 32)
            {
                return;
            }
            for (int i = 0; i < b.Transactions.Count; i++)
            {
                BitcoinSyncTransaction t = b.Transactions[i];
                string sql = "Delete from coretransaction where txid=@txid;Insert into CoreTransaction (Time, BlockHash, TXID, BlockNumber, Sequence, Amount, Amounts, Recipients,"
                    + " Data) values (@time,@bh,@txid,@blocknum,@seq,@amt,@amounts,@recips,@data);";
                SqlCommand c = new SqlCommand(sql);

                c.Parameters.AddWithValue("@Time", t.Time);
                c.Parameters.AddWithValue("@bh", t.BlockHash);
                c.Parameters.AddWithValue("@txid", t.TXID);
                c.Parameters.AddWithValue("@blocknum", t.BlockNumber);
                c.Parameters.AddWithValue("@seq", t.Sequence);
                c.Parameters.AddWithValue("@amt", t.Amount);
                c.Parameters.AddWithValue("@amounts", t.Amounts);
                c.Parameters.AddWithValue("@recips", t.Recipients);
                
                c.Parameters.AddWithValue("@data", t.Data);
                SQLDatabase0.ExecuteNonQuery(c,"");
            }
        }


    }
}
