using System;
using System.Security.Cryptography;
using System.Text;

namespace PachinkoVR.Core {
    // The APK carries SHA-256 commitments, never an issuance secret or plaintext codes.
    // A positive value credits tickets. Negative values are stable Good IDs, not shelf indices.
    public sealed class VoucherBook {
        public const int Digits=16, Header=8, Record=34;
        public const string Magic="PIGPOP01";
        readonly byte[] bytes;
        public VoucherBook(byte[] data) {
            if(data==null||data.Length<=Header||(data.Length-Header)%Record!=0||
               Encoding.ASCII.GetString(data,0,Header)!=Magic)
                throw new ArgumentException("Invalid gift catalogue");
            bytes=data;
        }
        public static byte[] Digest(string code) {
            using(var hash=SHA256.Create())return hash.ComputeHash(Encoding.ASCII.GetBytes("PigPop/v1/"+code));
        }
        public bool Find(string code,out string stamp,out int reward) {
            stamp=null;reward=0;
            if(code==null||code.Length!=Digits)return false;
            foreach(char c in code)if(c<'0'||c>'9')return false;
            var hash=Digest(code);
            for(int p=Header;p<bytes.Length;p+=Record){
                if(bytes[p]!=hash[0]||bytes[p+1]!=hash[1])continue;
                int i=2;
                while(i<32&&bytes[p+i]==hash[i])i++;
                if(i!=32)continue;
                reward=unchecked((short)(bytes[p+32]|(bytes[p+33]<<8)));
                stamp=Convert.ToBase64String(hash);
                return reward!=0;
            }
            return false;
        }
    }
}
