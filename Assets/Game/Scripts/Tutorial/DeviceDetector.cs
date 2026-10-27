using YG;

namespace Tutorial
{
   
    public static class DeviceDetector
    {
        public static bool IsTouchDevice
        {
            get
            {
                return YG2.envir.isMobile || YG2.envir.isTablet;
            }
        }

        public static bool IsDesktopDevice
        {
            get
            {
                return YG2.envir.isDesktop;
            }
        }

        public static string DeviceType
        {
            get
            {
                return YG2.envir.deviceType;
            }
        }
    }
}