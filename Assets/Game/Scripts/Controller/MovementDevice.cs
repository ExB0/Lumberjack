using System.Runtime.InteropServices;
using UnityEngine;

namespace Controller
{
    public static class MovementDevice
    {
#if UNITY_EDITOR
        public static bool? EditorTouchOverride { get; set; }
#endif

        public static bool UseTouch
        {
            get
            {
#if UNITY_EDITOR
                return EditorTouchOverride ?? false;
#else
#if EnvirData_yg
                if (YG.YG2.isSDKEnabled)
                {
                    return YG.YG2.envir.isMobile || YG.YG2.envir.isTablet;
                }
#endif
#if UNITY_WEBGL
                return LumberjackIsTouchDevice() != 0;
#else
                return Application.isMobilePlatform;
#endif
#endif
            }
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOverride() => EditorTouchOverride = null;
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int LumberjackIsTouchDevice();
#endif
    }
}