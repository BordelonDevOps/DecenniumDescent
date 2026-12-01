#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    internal sealed class ConnectedCommandExampleIdsV1
    {
        private readonly HashSet<string> used;
        internal ConnectedCommandExampleIdsV1(IEnumerable<CommandReceipt> receipts,string principal)
        {
            used=new HashSet<string>(receipts.Where(x=>x.Principal==principal).Select(x=>x.Id),StringComparer.Ordinal);
        }
        internal static string Base36(long number)
        {
            if(number<0)throw new ArgumentOutOfRangeException(nameof(number));
            const string alphabet="0123456789abcdefghijklmnopqrstuvwxyz";
            var chars=new char[13];int position=chars.Length;
            do { chars[--position]=alphabet[(int)(number%36)];number/=36; }while(number!=0);
            return new string(chars,position,chars.Length-position);
        }
        internal string Allocate(long revision,CommandKind kind,int variant,int example)
        {
            if((int)kind<0||variant<0||example<0)throw new ArgumentOutOfRangeException();
            string prefix="hc1.r"+Base36(revision)+".k"+Base36((int)kind)+".v"+Base36(variant)+".e"+Base36(example)+".n";
            long bound=checked((long)used.Count+1);
            for(long nonce=0;nonce<bound;nonce=checked(nonce+1)) {
                string id=prefix+Base36(nonce);
                if(used.Add(id))return id;
            }
            throw new InvalidOperationException("Finite example identity allocation failed.");
        }
    }
}
#endif
