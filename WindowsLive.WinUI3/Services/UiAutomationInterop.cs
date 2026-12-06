using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UIAutomationClient
{
    public enum TreeScope
    {
        TreeScope_Element = 1,
        TreeScope_Children = 2,
        TreeScope_Descendants = 4,
        TreeScope_Subtree = 7
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct tagRECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [ComImport, Guid("FF48DBA4-60EF-4201-AA87-54103EEF594E")]
    public class CUIAutomation { }

    [ComImport, Guid("352FFBA8-0973-437C-A61F-F64CAFD81DF9")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationCondition { }

    [ComImport, Guid("FB377FBE-8EA6-46D5-9C73-6499642D3059")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationInvokePattern
    {
        void Invoke();
    }

    [ComImport, Guid("14314595-B4BC-4055-95F2-58F2E42C9855")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationElementArray
    {
        int Length { get; }
        IUIAutomationElement GetElement(int index);
    }

    [ComImport, Guid("4042C624-389C-4AFC-A630-9DF854A541FC")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationTreeWalker
    {
        IUIAutomationElement GetParentElement(IUIAutomationElement element);
    }

    [ComImport, Guid("D22108AA-8AC5-49A5-837B-37BBB3D7591E")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationElement
    {
        void SetFocus();
        IntPtr GetRuntimeId();
        IUIAutomationElement FindFirst(TreeScope scope, IUIAutomationCondition condition);
        IUIAutomationElementArray FindAll(TreeScope scope, IUIAutomationCondition condition);
        IUIAutomationElement FindFirstBuildCache(TreeScope scope, IUIAutomationCondition condition, IntPtr cacheRequest);
        IUIAutomationElementArray FindAllBuildCache(TreeScope scope, IUIAutomationCondition condition, IntPtr cacheRequest);
        IUIAutomationElement BuildUpdatedCache(IntPtr cacheRequest);
        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCurrentPropertyValue(int propertyId);
        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCurrentPropertyValueEx(int propertyId, int ignoreDefaultValue);
        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCachedPropertyValue(int propertyId);
        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCachedPropertyValueEx(int propertyId, int ignoreDefaultValue);
        IntPtr GetCurrentPatternAs(int patternId, ref Guid riid);
        IntPtr GetCachedPatternAs(int patternId, ref Guid riid);
        [return: MarshalAs(UnmanagedType.IUnknown)]
        object? GetCurrentPattern(int patternId);
    }

    [ComImport, Guid("30CBE57D-D9D0-452A-AB13-7AC5AC4825EE")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomation
    {
        int CompareElements(IUIAutomationElement el1, IUIAutomationElement el2);
        int CompareRuntimeIds(IntPtr runtimeId1, IntPtr runtimeId2);
        IUIAutomationElement GetRootElement();
        IUIAutomationElement ElementFromHandle(IntPtr hwnd);
        IUIAutomationElement ElementFromPoint(long pt);
        IUIAutomationElement GetFocusedElement();
        IUIAutomationElement GetRootElementBuildCache(IntPtr cacheRequest);
        IUIAutomationElement ElementFromHandleBuildCache(IntPtr hwnd, IntPtr cacheRequest);
        IUIAutomationElement ElementFromPointBuildCache(long pt, IntPtr cacheRequest);
        IUIAutomationElement GetFocusedElementBuildCache(IntPtr cacheRequest);
        IUIAutomationTreeWalker CreateTreeWalker(IUIAutomationCondition pCondition);
        IUIAutomationTreeWalker ControlViewWalker { get; }
        IUIAutomationTreeWalker ContentViewWalker { get; }
        IUIAutomationTreeWalker RawViewWalker { get; }
        IUIAutomationCondition RawViewCondition { get; }
        IUIAutomationCondition ControlViewCondition { get; }
        IUIAutomationCondition ContentViewCondition { get; }
        IntPtr CreateCacheRequest();
        IUIAutomationCondition CreateTrueCondition();
        IUIAutomationCondition CreateFalseCondition();
        IUIAutomationCondition CreatePropertyCondition(int propertyId, [MarshalAs(UnmanagedType.Struct)] object value);
    }
}

namespace WindowsLive.Services
{
    using UIAutomationClient;

    internal static class UiAutoHelper
    {
        private const int UIA_BoundingRectanglePropertyId = 30001;
        private const int UIA_ProcessIdPropertyId = 30002;
        private const int UIA_ControlTypePropertyId = 30003;
        private const int UIA_NamePropertyId = 30005;
        private const int UIA_IsEnabledPropertyId = 30010;
        private const int UIA_AutomationIdPropertyId = 30011;
        private const int UIA_ButtonControlTypeId = 50000;
        private const int UIA_TextControlTypeId = 50020;
        private const int UIA_InvokePatternId = 10000;

        private static IUIAutomation CreateClient() => (IUIAutomation)new CUIAutomation();

        public static IUIAutomationElement? FromHandle(IntPtr hwnd)
        {
            try { return CreateClient().ElementFromHandle(hwnd); }
            catch { return null; }
        }

        public static List<IUIAutomationElement> FindByProcessId(int pid)
        {
            var result = new List<IUIAutomationElement>();
            try
            {
                var uia = CreateClient();
                var root = uia.GetRootElement();
                if (root == null) return result;
                var cond = uia.CreatePropertyCondition(UIA_ProcessIdPropertyId, pid);
                var arr = root.FindAll(TreeScope.TreeScope_Subtree, cond);
                if (arr != null)
                {
                    for (int i = 0; i < arr.Length; i++) result.Add(arr.GetElement(i));
                }
            }
            catch { }
            return result;
        }

        public static List<IUIAutomationElement> FindButtons(IUIAutomationElement scope)
            => FindByControlType(scope, UIA_ButtonControlTypeId);

        public static List<IUIAutomationElement> FindTexts(IUIAutomationElement scope)
            => FindByControlType(scope, UIA_TextControlTypeId);

        private static List<IUIAutomationElement> FindByControlType(IUIAutomationElement scope, int controlTypeId)
        {
            var result = new List<IUIAutomationElement>();
            try
            {
                var uia = CreateClient();
                var cond = uia.CreatePropertyCondition(UIA_ControlTypePropertyId, controlTypeId);
                var arr = scope.FindAll(TreeScope.TreeScope_Subtree, cond);
                if (arr != null)
                {
                    for (int i = 0; i < arr.Length; i++) result.Add(arr.GetElement(i));
                }
            }
            catch { }
            return result;
        }

        public static IUIAutomationElement? GetParent(IUIAutomationElement element)
        {
            try { return CreateClient().ControlViewWalker.GetParentElement(element); }
            catch { return null; }
        }

        public static string GetName(IUIAutomationElement el)
        {
            try { return el.GetCurrentPropertyValue(UIA_NamePropertyId) as string ?? string.Empty; }
            catch { return string.Empty; }
        }

        public static string GetAutomationId(IUIAutomationElement el)
        {
            try { return el.GetCurrentPropertyValue(UIA_AutomationIdPropertyId) as string ?? string.Empty; }
            catch { return string.Empty; }
        }

        public static bool GetIsEnabled(IUIAutomationElement el)
        {
            try { return el.GetCurrentPropertyValue(UIA_IsEnabledPropertyId) is bool b && b; }
            catch { return false; }
        }

        public static tagRECT GetBoundingRect(IUIAutomationElement el)
        {
            try
            {
                if (el.GetCurrentPropertyValue(UIA_BoundingRectanglePropertyId) is double[] arr && arr.Length >= 4)
                {
                    return new tagRECT
                    {
                        left = (int)arr[0],
                        top = (int)arr[1],
                        right = (int)(arr[0] + arr[2]),
                        bottom = (int)(arr[1] + arr[3])
                    };
                }
            }
            catch { }
            return default;
        }

        public static bool TryInvoke(IUIAutomationElement? element)
        {
            if (element == null) return false;
            try
            {
                var obj = element.GetCurrentPattern(UIA_InvokePatternId);
                if (obj is IUIAutomationInvokePattern inv)
                {
                    inv.Invoke();
                    return true;
                }
            }
            catch { }
            return false;
        }
    }
}
