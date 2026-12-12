using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static BMSCommon.Encryption;

namespace BMSCommon.Model
{

	public class xNFT
	{
        public string Category { get; set; }  // ORPHAN,GENERAL,CHRISTIAN
		public string Name { get; set; }
		public string Action { get; set; }
		public string Description { get; set; }
		public string AssetURL { get; set; }
		public string JsonURL { get; set; }
		public string id { get; set; }
		public string Signer { get; set; }
		public string Signature { get; set; }
		public string Message { get; set; }
		// Memory Only
		public string _PrivKey { get; set; }
		public xNFT()
		{
			Category = string.Empty;	
			Name = string.Empty;	
			Action = string.Empty;	
			Description = string.Empty;
			AssetURL = string.Empty;
			JsonURL = string.Empty;
			id = String.Empty;
			Signer = string.Empty;
			Signature = string.Empty;
			Message = string.Empty;
			_PrivKey = String.Empty;
		}

        public double BuyItNowAmount { get; set; }
		public int SoulBound { get; set; }
		public int Marketable { get; set; }
		public int Deleted { get; set; }
		public int Version { get; set; }

    }



    public class RetiredNFTBuy
	{
		public bool TestNet = false;
		public string ID = string.Empty;
		public double Amount = 0;
		public string PrivateKey = String.Empty;
		public User Buyer;
		public RetiredNFT NFT;
		
		public RetiredNFTBuy()
		{
			PrivateKey = String.Empty;
			Buyer = new User();
			NFT = new RetiredNFT();
		}
	}
	public class RetiredNFTSearch
	{
		public string Chain = String.Empty;
		public string Address = String.Empty;
		public string Types = String.Empty;
		public string ID = String.Empty;
	}


	public class RetiredNFT
	{
		public enum NFTCategory
		{
			GENERAL,
			CHRISTIAN,
			ORPHAN
		};

		public string Name { get; set; }
		public string Action { get; set; }
		public string Description { get; set; }
		public string TreasureChestDescription { get; set; }

		public string AssetURL { get; set; }
		public string TreasureChestURL { get; set; }
		public string ERC20Signature { get; set; } = String.Empty;

		public string JSONURL { get; set; }
		public string TreasureChestJSONURL { get; set; }

		public string TokenID { get; set; }
		public int time { get; set; }
		public string id { get; set; }
		public DateTime updated { get; set; }
		public string Type { get; set; }
		public double BuyItNowAmount { get; set; }
		public string OwnerERC20Address { get; set; }
		public string OwnerBBPAddress { get; set; }
		public string TreasureChest { get; set; }
		public string ContractAddress { get; set; }
		

		public int SoulBound { get; set; }
		public string LastOwnerERC20Address { get; set; }
		public int Marketable { get; set; }
		public int Deleted { get; set; }
		public int hidden { get; set; }
		public int Version { get; set; }
		public string TXID { get; set; }
		public string Chain { get; set; }
		public string Category { get; set; } = String.Empty;

		public string GetHash()
		{
			return Encryption.GetSha256HashI(AssetURL);
		}

		public RetiredNFT()
		{
			Marketable = 0;
			Action = "CREATE";
			OwnerERC20Address = "";
			OwnerBBPAddress = "";
			TreasureChestURL = String.Empty;
			Version = 4;
			TreasureChest = String.Empty;	
			TreasureChestJSONURL = String.Empty;
			Deleted = 0;
			hidden = 0;
			ContractAddress = String.Empty;
		}

		public NFTCategory GetCategory()
		{
			NFTCategory n1 = 0;
			if (this.Type.ToLower() == "christian")
			{
				n1 = NFTCategory.CHRISTIAN;
			}
			else if (this.Type.ToLower() == "orphan")
			{
				n1 = NFTCategory.ORPHAN;
			}
			else
			{
				n1 = NFTCategory.GENERAL;
			}
			return n1;
		}


		private static bool ContainsKey(List<RetiredNFT> n, string id)
		{
			for (int i = 0; i < n.Count; i++)
			{
				if (n[i].GetHash() == id)
					return true;
			}
			return false;
		}
	}
}
