using System.Runtime.InteropServices;
using UnityEngine;

namespace SantaDrift.UnityDemo
{
    // Funcions del navegador que el joc necessita al mòbil: teclat, compartir, tacte i pantalla completa.
    public static class WebPlatform
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern string SantaDriftPrompt(string title, string value);
        [DllImport("__Internal")] static extern int SantaDriftShare(string text);
        [DllImport("__Internal")] static extern int SantaDriftIsTouch();
        [DllImport("__Internal")] static extern void SantaDriftFullscreen();
        [DllImport("__Internal")] static extern int SantaDriftCanFullscreen();
        [DllImport("__Internal")] static extern void SantaDriftMobileInit();
        [DllImport("__Internal")] static extern float SantaDriftTilt();
        [DllImport("__Internal")] static extern int SantaDriftTiltState();
        [DllImport("__Internal")] static extern int SantaDriftIsStandalone();
#endif
        public static bool IsBrowser => Application.platform == RuntimePlatform.WebGLPlayer;

        public static bool UrlFlag(string name)
        {
            string url = Application.absoluteURL ?? "";
            return url.Contains("?" + name + "=1") || url.Contains("&" + name + "=1");
        }

        public static string UrlValue(string name)
        {
            string url = Application.absoluteURL ?? "";
            int query = url.IndexOf('?');
            if (query < 0) return "";
            foreach (var part in url.Substring(query + 1).Split('&', '#'))
                if (part.StartsWith(name + "=")) return System.Uri.UnescapeDataString(part.Substring(name.Length + 1));
            return "";
        }

        public static string PageAddress
        {
            get
            {
                string url = Application.absoluteURL ?? "";
                int cut = url.IndexOfAny(new[] { '?', '#' });
                return cut >= 0 ? url.Substring(0, cut) : url;
            }
        }

        public static bool IsTouchDevice
        {
            get
            {
                if (UrlFlag("touch")) return true;
                if (UrlFlag("keyboard")) return false;
#if UNITY_WEBGL && !UNITY_EDITOR
                if (SantaDriftIsTouch() == 1) return true;
#endif
                return Application.isMobilePlatform;
            }
        }

        // Null when the platform has no dialog: the caller keeps its own text field.
        public static string Prompt(string title, string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return SantaDriftPrompt(title, value ?? "");
#else
            return null;
#endif
        }

        public static int Share(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return SantaDriftShare(text);
#else
            GUIUtility.systemCopyBuffer = text;
            return 2;
#endif
        }

        public static bool CanToggleFullscreen
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return SantaDriftCanFullscreen() == 1;
#else
                return true;
#endif
            }
        }

        // Instal·la al navegador la pantalla completa automàtica del mòbil i la lectura de la inclinació.
        public static void InitMobile()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SantaDriftMobileInit();
#endif
        }

        // Inclinació del telèfon en graus (positiu = cap a la dreta), o null si encara no n'hi ha.
        public static float? Tilt
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                float v = SantaDriftTilt();
                return v < -900 ? (float?)null : v;
#else
                return null;
#endif
            }
        }

        public static bool TiltUnavailable
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return SantaDriftTiltState() == 2;
#else
                return true;
#endif
            }
        }

        // Obert com a app des de la pantalla d'inici: ja és a pantalla completa.
        public static bool IsStandalone
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return SantaDriftIsStandalone() == 1;
#else
                return false;
#endif
            }
        }

        public static void ToggleFullscreen()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SantaDriftFullscreen();
#else
            Screen.fullScreen = !Screen.fullScreen;
#endif
        }
    }
}
