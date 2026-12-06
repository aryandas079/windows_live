using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace WindowsLive.Services;

public static class AnimationExtensions
{
    private static readonly ConditionalWeakTable<DependencyObject, Dictionary<string, Storyboard>> ActiveStoryboards = new();

    public static void BeginAnimation(this DependencyObject target, DependencyProperty property, DoubleAnimation? animation)
    {
        string path = ResolvePropertyPath(property);
        var map = ActiveStoryboards.GetOrCreateValue(target);

        if (map.TryGetValue(path, out var existing))
        {
            existing.Stop();
            map.Remove(path);
        }

        if (animation == null) return;

        animation.EnableDependentAnimation = true;
        var sb = new Storyboard();
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, path);
        sb.Children.Add(animation);

        map[path] = sb;
        sb.Completed += (_, _) =>
        {
            if (map.TryGetValue(path, out var current) && ReferenceEquals(current, sb))
            {
                map.Remove(path);
            }
        };
        sb.Begin();
    }

    public static double GetAnimationBaseValue(this DependencyObject target, DependencyProperty property)
    {
        return Convert.ToDouble(target.GetValue(property));
    }

    public static bool HasAnimatedProperties(this UIElement target)
    {
        return ActiveStoryboards.TryGetValue(target, out var map) && map.Count > 0;
    }

    private static string ResolvePropertyPath(DependencyProperty property)
    {
        if (property == UIElement.OpacityProperty) return "Opacity";
        if (property == FrameworkElement.WidthProperty) return "Width";
        if (property == FrameworkElement.HeightProperty) return "Height";
        if (property == TranslateTransform.XProperty) return "X";
        if (property == TranslateTransform.YProperty) return "Y";
        if (property == RotateTransform.AngleProperty) return "Angle";
        if (property == ScaleTransform.ScaleXProperty) return "ScaleX";
        if (property == ScaleTransform.ScaleYProperty) return "ScaleY";
        return "Opacity";
    }
}
