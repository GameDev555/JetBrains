// Dummy attributes for backward compatibility with older Unity versions
#if !UNITY_6000_6_OR_NEWER
using System;

namespace Unity.Scripting.LifecycleManagement
{
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Struct|AttributeTargets.Property|AttributeTargets.Field|AttributeTargets.Event, AllowMultiple = true)]
    public sealed class AutoStaticsCleanupAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Struct|AttributeTargets.Property|AttributeTargets.Field|AttributeTargets.Event, AllowMultiple = false)]
    public sealed class NoAutoStaticsCleanupAttribute : Attribute
    {
    }
}
#endif
