
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UG.Framework
{
    [Serializable]
    public class UBundleInfo
    {
        [SerializeField]
        private string BundleName;

        [SerializeField]
        private long Length;

        [SerializeField]
        private string Hash;

        [SerializeField]
        private long CRC;

        [SerializeField]
        private UBundleID BundleID = null;

        //[SerializeField]
        //private string CategoryKey; //이걸 남겨둘지 고민 필요없는 기능일 확률이 높음

        public string GetBundleName()
        {
            return BundleName;
        }

        public long GetLength()
        {
            return Length;
        }

        public UBundleID GetBundleID()
        {
            return BundleID;
        }

        //public string GetCategoryKey()
        //{
        //    return CategoryKey;
        //}

        public Hash128 GetHash()
        {
            return Hash128.Parse(Hash);
        }

        public uint GetCRC()
        {
            return (uint)CRC;
        }

        public UBundleInfo(string InBundleName/*, string InCategoryKey*/)
        {
            BundleID = new UBundleID(this);

            BundleName = InBundleName;
            //CategoryKey = InCategoryKey;
        }

        public void Copy(UBundleInfo InBundleInfo)
        {
            BundleName = InBundleInfo.BundleName;
            Length = InBundleInfo.Length;
            Hash = InBundleInfo.Hash;
            CRC = InBundleInfo.CRC;
            BundleID = InBundleInfo.BundleID;
            //CategoryKey = InBundleInfo.CategoryKey;
        }

        public void SetVersion(long InLength, string InHash, uint InCRC)
        {
            Length = InLength;
            Hash = InHash;
            CRC = InCRC;
        }

        public bool NeedPatch(UBundleInfo InWWWBundleData)
        {
            if (Hash == null || InWWWBundleData.Hash == null)
            {
#if USE_PATCH_FILE_LOG
            HLogger.Log("Bundle Collect! (Hash == null || InWWWBundleData.Hash == null) ");
#endif

                return true;
            }
            else if (!Hash.Equals(InWWWBundleData.Hash))
            {
#if USE_PATCH_FILE_LOG
            HLogger.Log("Bundle Collect! (Different Hash) " + Hash + "  -  " + InWWWBundleData.Hash);
#endif

                return true;
            }
            else if (CRC != InWWWBundleData.CRC)
            {
#if USE_PATCH_FILE_LOG
            HLogger.Log("Bundle Collect! (Different CRC) " + CRC + "  -  " + InWWWBundleData.CRC);
#endif

                return true;
            }
            else if (Length != InWWWBundleData.Length)
            {
#if USE_PATCH_FILE_LOG
            HLogger.Log("Bundle Collect! (Different Length) " + Length + "  -  " + InWWWBundleData.Length);
#endif

                return true;
            }
            else if (BundleName != InWWWBundleData.BundleName)
            {
#if USE_PATCH_FILE_LOG
            HLogger.Log("Bundle Collect! (Different BundleName) " + BundleName + "  -  " + InWWWBundleData.BundleName);
#endif

                return true;
            }
//            else if (CategoryKey != InWWWBundleData.CategoryKey)
//            {
//#if USE_PATCH_FILE_LOG
//            HLogger.Log("Bundle Collect! (Different CategoryKey) " + CategoryKey + "  -  " + InWWWBundleData.CategoryKey);
//#endif

//                return true;
//            }

            return false;
        }
    }


}
