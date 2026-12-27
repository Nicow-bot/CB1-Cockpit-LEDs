// The page's own look: framed cards, tabs, flat buttons and "?" help bubbles. Check boxes, lists and sliders keep SimHub's theme.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace PxnCb1
{
    static class Cb1Look
    {
        // Text colours come from the page, so they follow SimHub's theme
        const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='button' TargetType='Button'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Foreground' Value='{Binding Foreground, RelativeSource={RelativeSource AncestorType=UserControl}}'/>
    <Setter Property='Background' Value='#308CA0B8'/>
    <Setter Property='BorderBrush' Value='#708CA0B8'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}' CornerRadius='5'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A9BFF'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A9BFF'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.7'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.4'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='tab' TargetType='RadioButton'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Foreground' Value='{Binding Foreground, RelativeSource={RelativeSource AncestorType=UserControl}}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='RadioButton'>
          <Border x:Name='b' Background='Transparent' BorderBrush='Transparent' BorderThickness='1' Padding='14,6,14,7' CornerRadius='6'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#308CA0B8'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A9BFF'/></Trigger>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='b' Property='Background' Value='#2D6CDF'/>
              <Setter Property='Foreground' Value='White'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

        [ThreadStatic] static ResourceDictionary styles;   // styles belong to the UI thread that made them
        static Style Get(string key)
        {
            if (styles == null) styles = (ResourceDictionary)XamlReader.Parse(Xaml);
            return (Style)styles[key];
        }

        static SolidColorBrush Rgba(byte a, byte r, byte g, byte b) { SolidColorBrush x = new SolidColorBrush(Color.FromArgb(a, r, g, b)); x.Freeze(); return x; }
        static readonly Brush CardBack = Rgba(0x1C, 0x8C, 0xA0, 0xB8), CardLine = Rgba(0x90, 0x2D, 0x6C, 0xDF), TitleText = Rgba(0xFF, 0x5A, 0x9B, 0xFF), Faint = Rgba(0x70, 0x8C, 0xA0, 0xB8);

        public static Button Button(string text)
        {
            return new Button { Content = text, Style = Get("button"), Padding = new Thickness(12, 5, 12, 5) };
        }

        public static Button Swatch(double size, Brush color, string tip)
        {
            return new Button { Style = Get("button"), Width = size, Height = size, Background = color, ToolTip = tip };
        }

        public static Button Play(Action run)
        {
            Button b = new Button { Content = "▶", Style = Get("button"), Width = 28, Height = 22, FontSize = 10, ToolTip = Loc.T("try") };
            b.Click += delegate { run(); };
            return b;
        }

        public static RadioButton Tab(string text)
        {
            return new RadioButton { Content = text, Style = Get("tab"), GroupName = "Cb1Tabs", Margin = new Thickness(0, 0, 4, 0) };
        }

        // Framed block with a title. help: longer explanation, in a "?" bubble next to the title.
        public static Border Card(string title, string help, params UIElement[] content)
        {
            StackPanel sp = new StackPanel();
            StackPanel head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            head.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), FontWeight = FontWeights.Bold, FontSize = 12, Foreground = TitleText, VerticalAlignment = VerticalAlignment.Center });
            if (help != null) head.Children.Add(Help(help));
            sp.Children.Add(head);
            foreach (UIElement e in content) sp.Children.Add(e);
            return new Border { Background = CardBack, BorderBrush = CardLine, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 14, 12), Margin = new Thickness(0, 0, 0, 10), Child = sp };
        }

        public static Border Help(string text)
        {
            Border b = new Border
            {
                Width = 17, Height = 17, CornerRadius = new CornerRadius(8.5), Background = Faint, Cursor = Cursors.Help,
                Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = "?", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                ToolTip = new ToolTip { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 340 } }
            };
            ToolTipService.SetInitialShowDelay(b, 100);
            ToolTipService.SetShowDuration(b, 60000);
            return b;
        }

        // A check box followed by its "?" bubble
        public static StackPanel WithHelp(FrameworkElement e, string help)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = e.Margin };
            e.Margin = new Thickness(0);
            e.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(e);
            row.Children.Add(Help(help));
            return row;
        }

        public static TextBlock Note(string text)
        {
            return new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Left, Opacity = 0.7, Margin = new Thickness(0, 2, 0, 4), FontSize = 11.5 };
        }

        // Name on the left, control on the right, aligned from one row to the next
        public static DockPanel Row(string label, FrameworkElement control)
        {
            DockPanel row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            TextBlock t = new TextBlock { Text = label, Width = 150, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            DockPanel.SetDock(t, Dock.Left);
            row.Children.Add(t);
            control.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(control);
            return row;
        }
    }
}
