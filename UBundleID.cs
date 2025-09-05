using System;

namespace UG.Framework
{
    [Serializable]
    public class UBundleID
    {
        private UBundleInfo BundleInfo = null;


        public UBundleID(UBundleInfo InBundleInfo)
        {
            BundleInfo = InBundleInfo;
        }

        public string GetBundleName()
        {
            if (BundleInfo != null)
            {
                return BundleInfo.GetBundleName();
            }

            return "";
        }

        public uint GetCRC()
        {
            if (BundleInfo != null)
            {
                return BundleInfo.GetCRC();
            }

            return 0;
        }

        public bool IsResourcesType()
        {
            if (BundleInfo == null)
            {
                return true;
            }

            return false;
        }

        public static bool CheckValid(UBundleID BundleID)
        {
            return true;
        }

        public static UBundleID NullBundleID = new UBundleID(null);
    }

}
