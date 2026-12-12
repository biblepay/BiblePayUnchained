using System.Collections.Generic;

namespace BBP.WIDGET.UI.Internal
{
    public static class BibleRef
    {
        public static Bible _bible = new Bible();
    }
    public class Bible
    {
        private NBitcoin.Crypto.BibleHash _kjv = new NBitcoin.Crypto.BibleHash();

        public string GetVerse(string sBook, int iChapter, int iVerse)
        {
            string sBook1 = _kjv.GetBookByName(sBook);
            int iStart = 0;
            int iEnd = 0;
            _kjv.GetBookStartEnd(sBook, ref iStart, ref iEnd);
            string h = _kjv.GetVerse(sBook, iChapter, iVerse, iStart, iEnd);
            return h.Trim();
        }
        public List<string> GetBookList()
        {
            return _kjv.GetBookList();
        }
        public string GetBookByName(string sBook)
        {
            return _kjv.GetBookByName(sBook);
        }
    }
}
