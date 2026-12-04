// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Obsidian/Anthracite/Sunset-Orange WPF theme & vector icon factory
using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace ExelityLauncher
{
    internal static class ThemeFactory
    {
        public static readonly Color BgObsidian = Color.FromRgb(10, 11, 15);
        public static readonly Color BgCard = Color.FromRgb(18, 20, 27);
        public static readonly Color BgCardAlt = Color.FromRgb(22, 25, 34);
        public static readonly Color BgInput = Color.FromRgb(15, 17, 24);
        public static readonly Color BorderSubtle = Color.FromRgb(38, 42, 56);
        public static readonly Color BorderHover = Color.FromRgb(64, 71, 92);
        public static readonly Color AccentOrange = Color.FromRgb(255, 123, 28);
        public static readonly Color AccentOrangeLight = Color.FromRgb(255, 154, 60);
        public static readonly Color AccentOrangeDeep = Color.FromRgb(224, 82, 0);
        public static readonly Color TextPrimary = Color.FromRgb(243, 245, 250);
        public static readonly Color TextSecondary = Color.FromRgb(162, 170, 188);
        public static readonly Color TextMuted = Color.FromRgb(112, 120, 140);
        public static readonly Color StatusGreen = Color.FromRgb(40, 204, 113);
        public static readonly Color StatusAmber = Color.FromRgb(245, 166, 35);
        public static readonly Color StatusRed = Color.FromRgb(240, 82, 82);

        public static SolidColorBrush Brush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static DropShadowEffect OrangeGlow(double radius = 14, double opacity = 0.35)
        {
            return new DropShadowEffect
            {
                Color = AccentOrange,
                BlurRadius = radius,
                ShadowDepth = 0,
                Opacity = opacity
            };
        }

        public static ResourceDictionary BuildThemeResources()
        {
            string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

  <!-- Custom Dark TextBox -->
  <Style x:Key='DarkTextBox' TargetType='TextBox'>
    <Setter Property='Background' Value='#0E1017'/>
    <Setter Property='Foreground' Value='#EEF1F8'/>
    <Setter Property='CaretBrush' Value='#FF7B1C'/>
    <Setter Property='SelectionBrush' Value='#FF7B1C'/>
    <Setter Property='BorderBrush' Value='#262B3A'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='10,6'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border x:Name='bd' Background='{TemplateBinding Background}'
                  BorderBrush='{TemplateBinding BorderBrush}'
                  BorderThickness='{TemplateBinding BorderThickness}'
                  CornerRadius='6' SnapsToDevicePixels='True'>
            <ScrollViewer x:Name='PART_ContentHost' Margin='0' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='#3F465C'/>
            </Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='#FF7B1C'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.5'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Custom Dark Action Button -->
  <Style x:Key='DarkButton' TargetType='Button'>
    <Setter Property='Background' Value='#171A24'/>
    <Setter Property='Foreground' Value='#E9EDF5'/>
    <Setter Property='BorderBrush' Value='#2B3142'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='12,7'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd' Background='{TemplateBinding Background}'
                  BorderBrush='{TemplateBinding BorderBrush}'
                  BorderThickness='{TemplateBinding BorderThickness}'
                  CornerRadius='6' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>
            <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'
                              VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#202533'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='#FF7B1C'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#271A11'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='#FF9436'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Big Glowing Orange Launch CTA -->
  <Style x:Key='OrangeLaunchButton' TargetType='Button'>
    <Setter Property='Foreground' Value='#FFFFFF'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='16'/>
    <Setter Property='FontWeight' Value='Bold'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Padding' Value='24,0'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd' CornerRadius='8' Padding='{TemplateBinding Padding}'
                  BorderBrush='#FFB057' BorderThickness='1' SnapsToDevicePixels='True'>
            <Border.Background>
              <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
                <GradientStop Color='#FF9526' Offset='0.0'/>
                <GradientStop Color='#FF6F0F' Offset='0.55'/>
                <GradientStop Color='#DC4A00' Offset='1.0'/>
              </LinearGradientBrush>
            </Border.Background>
            <Border.Effect>
              <DropShadowEffect Color='#FF6E0A' BlurRadius='18' ShadowDepth='0' Opacity='0.5'/>
            </Border.Effect>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='#FFD08A'/>
              <Setter TargetName='bd' Property='Background'>
                <Setter.Value>
                  <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
                    <GradientStop Color='#FFA83D' Offset='0.0'/>
                    <GradientStop Color='#FF7E1F' Offset='0.55'/>
                    <GradientStop Color='#E85708' Offset='1.0'/>
                  </LinearGradientBrush>
                </Setter.Value>
              </Setter>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Background'>
                <Setter.Value>
                  <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
                    <GradientStop Color='#DE6C08' Offset='0.0'/>
                    <GradientStop Color='#BA3F00' Offset='1.0'/>
                  </LinearGradientBrush>
                </Setter.Value>
              </Setter>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.5'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Custom Dark ComboBoxItem -->
  <Style TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='#E8ECF5'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Padding' Value='10,7'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBoxItem'>
          <Border x:Name='bd' Background='{TemplateBinding Background}'
                  Padding='{TemplateBinding Padding}' CornerRadius='4' Margin='3,1'>
            <ContentPresenter VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsHighlighted' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#2A1C12'/>
              <Setter Property='Foreground' Value='#FF9B42'/>
            </Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#231914'/>
              <Setter Property='Foreground' Value='#FF8726'/>
              <Setter Property='FontWeight' Value='SemiBold'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Foreground' Value='#5C6478'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Custom Dark ComboBox -->
  <Style x:Key='DarkComboBox' TargetType='ComboBox'>
    <Setter Property='Foreground' Value='#EEF1F8'/>
    <Setter Property='Background' Value='#131620'/>
    <Setter Property='BorderBrush' Value='#2A3040'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Height' Value='34'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBox'>
          <Grid>
            <ToggleButton x:Name='ToggleBtn' Focusable='False'
                          IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                          ClickMode='Press'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='ToggleButton'>
                  <Border x:Name='bd' Background='#131620' BorderBrush='#2A3040'
                          BorderThickness='1' CornerRadius='6' SnapsToDevicePixels='True'>
                    <Grid>
                      <Grid.ColumnDefinitions>
                        <ColumnDefinition Width='*'/>
                        <ColumnDefinition Width='28'/>
                      </Grid.ColumnDefinitions>
                      <Path x:Name='Arrow' Grid.Column='1' HorizontalAlignment='Center' VerticalAlignment='Center'
                            Data='M 0 0 L 4.5 4.5 L 9 0' Stroke='#9BA4B8' StrokeThickness='1.6'
                            StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
                    </Grid>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                      <Setter TargetName='bd' Property='BorderBrush' Value='#FF7B1C'/>
                      <Setter TargetName='Arrow' Property='Stroke' Value='#FF9436'/>
                    </Trigger>
                    <Trigger Property='IsChecked' Value='True'>
                      <Setter TargetName='bd' Property='BorderBrush' Value='#FF7B1C'/>
                      <Setter TargetName='Arrow' Property='Stroke' Value='#FF7B1C'/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>

            <ContentPresenter x:Name='ContentSite' IsHitTestVisible='False'
                              Content='{TemplateBinding SelectionBoxItem}'
                              ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                              Margin='10,0,30,0' VerticalAlignment='Center' HorizontalAlignment='Left'/>

            <Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
                   AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
              <Border x:Name='DropDownBorder' MinWidth='{TemplateBinding ActualWidth}'
                      MaxHeight='260' Margin='0,3,0,0'
                      Background='#131620' BorderBrush='#343B4E' BorderThickness='1' CornerRadius='6'>
                <Border.Effect>
                  <DropShadowEffect Color='#000000' BlurRadius='14' ShadowDepth='4' Opacity='0.65'/>
                </Border.Effect>
                <ScrollViewer Margin='0,3' SnapsToDevicePixels='True'>
                  <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Custom Orange CheckBox -->
  <Style x:Key='OrangeCheckBox' TargetType='CheckBox'>
    <Setter Property='Foreground' Value='#E8ECF5'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <Grid VerticalAlignment='Center'>
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width='Auto'/>
              <ColumnDefinition Width='*'/>
            </Grid.ColumnDefinitions>
            <Border x:Name='box' Width='18' Height='18' CornerRadius='4'
                    Background='#151924' BorderBrush='#384056' BorderThickness='1.3'
                    VerticalAlignment='Center' Margin='0,0,9,0'>
              <Path x:Name='chk' Data='M 3.5 8.5 L 7 12 L 13.5 4.5'
                    Stroke='#FFFFFF' StrokeThickness='2.1' StrokeStartLineCap='Round'
                    StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>
            </Border>
            <ContentPresenter Grid.Column='1' VerticalAlignment='Center'/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='box' Property='Background' Value='#FF7B1C'/>
              <Setter TargetName='box' Property='BorderBrush' Value='#FFA046'/>
              <Setter TargetName='chk' Property='Visibility' Value='Visible'/>
            </Trigger>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='box' Property='BorderBrush' Value='#FF9436'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.45'/>
              <Setter Property='Cursor' Value='Arrow'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Custom Orange RadioButton -->
  <Style x:Key='OrangeRadioButton' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='#DCE1ED'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='RadioButton'>
          <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
            <Grid Width='16' Height='16' Margin='0,0,7,0' VerticalAlignment='Center'>
              <Ellipse x:Name='outer' Fill='#141722' Stroke='#434B61' StrokeThickness='1.5'/>
              <Ellipse x:Name='inner' Width='8' Height='8' Fill='#FF7B1C' Visibility='Collapsed'/>
            </Grid>
            <ContentPresenter VerticalAlignment='Center'/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='outer' Property='Stroke' Value='#FF7B1C'/>
              <Setter TargetName='inner' Property='Visibility' Value='Visible'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='outer' Property='Stroke' Value='#FF9838'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Custom Dark ToolTip -->
  <Style TargetType='ToolTip'>
    <Setter Property='Background' Value='#181C28'/>
    <Setter Property='Foreground' Value='#E8ECF5'/>
    <Setter Property='BorderBrush' Value='#FF7B1C'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='10,7'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='MaxWidth' Value='340'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ToolTip'>
          <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
                  BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='6'
                  Padding='{TemplateBinding Padding}'>
            <ContentPresenter/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Slim Dark ScrollBar -->
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='7'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'>
                      <Border Background='#32384C' CornerRadius='3.5' Margin='1'/>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(xaml)))
            {
                return (ResourceDictionary)XamlReader.Load(ms);
            }
        }

        // Crisp vector icon factory (24x24 viewbox)
        public static Viewbox Icon(string pathData, Color color, double size = 16, bool filled = false)
        {
            var path = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData),
                Width = 24,
                Height = 24,
                Stretch = Stretch.Uniform
            };
            if (filled)
            {
                path.Fill = Brush(color);
            }
            else
            {
                path.Stroke = Brush(color);
                path.StrokeThickness = 1.9;
                path.StrokeStartLineCap = PenLineCap.Round;
                path.StrokeEndLineCap = PenLineCap.Round;
                path.StrokeLineJoin = PenLineJoin.Round;
            }
            return new Viewbox
            {
                Width = size,
                Height = size,
                Child = path,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        public static class Icons
        {
            public const string Home = "M3 10.5 L12 3 L21 10.5 V20 A1 1 0 0 1 20 21 H15 V14 H9 V21 H4 A1 1 0 0 1 3 20 Z";
            public const string Settings = "M12 8.5 A3.5 3.5 0 1 0 12 15.5 A3.5 3.5 0 1 0 12 8.5 M19.4 15 A1.65 1.65 0 0 0 19.73 16.82 L19.79 16.88 A2 2 0 1 1 16.96 19.71 L16.9 19.65 A1.65 1.65 0 0 0 15.08 19.32 A1.65 1.65 0 0 0 14.08 20.83 V21 A2 2 0 1 1 10.08 21 V20.91 A1.65 1.65 0 0 0 9 19.4 A1.65 1.65 0 0 0 7.18 19.73 L7.12 19.79 A2 2 0 1 1 4.29 16.96 L4.35 16.9 A1.65 1.65 0 0 0 4.68 15.08 A1.65 1.65 0 0 0 3.17 14.08 H3 A2 2 0 1 1 3 10.08 H3.09 A1.65 1.65 0 0 0 4.6 9 A1.65 1.65 0 0 0 4.27 7.18 L4.21 7.12 A2 2 0 1 1 7.04 4.29 L7.1 4.35 A1.65 1.65 0 0 0 8.92 4.68 H9 A1.65 1.65 0 0 0 10 3.17 V3 A2 2 0 1 1 14 3 V3.09 A1.65 1.65 0 0 0 15 4.6 A1.65 1.65 0 0 0 16.82 4.27 L16.88 4.21 A2 2 0 1 1 19.71 7.04 L19.65 7.1 A1.65 1.65 0 0 0 19.32 8.92 V9 A1.65 1.65 0 0 0 20.83 10 H21 A2 2 0 1 1 21 14 H20.91 A1.65 1.65 0 0 0 19.4 15 Z";
            public const string Chart = "M4 20 V14 M10 20 V8 M16 20 V11 M21 20 V4";
            public const string Logs = "M6 3 H15 L19 7 V21 H6 Z M15 3 V7 H19 M9 12 H16 M9 16 H14";
            public const string Info = "M12 2 A10 10 0 1 0 12 22 A10 10 0 1 0 12 2 M12 16 V11 M12 8 H12.01";
            public const string Monitor = "M3 5 H21 V16 H3 Z M8 20 H16 M12 16 V20";
            public const string Cpu = "M7 7 H17 V17 H7 Z M10 10 H14 V14 H10 Z M9 3 V7 M15 3 V7 M9 17 V21 M15 17 V21 M3 9 H7 M3 15 H7 M17 9 H21 M17 15 H21";
            public const string Gpu = "M3 7 H19 A2 2 0 0 1 21 9 V15 A2 2 0 0 1 19 17 H3 Z M8 12 A2 2 0 1 0 12 12 A2 2 0 1 0 8 12 M16 10 V14";
            public const string Ram = "M3 8 H21 V15 H3 Z M6 15 V18 M10 15 V18 M14 15 V18 M18 15 V18 M7 11 H9 M13 11 H15";
            public const string Star = "M12 2.5 L14.9 8.6 L21.5 9.4 L16.6 14 L17.9 20.5 L12 17.3 L6.1 20.5 L7.4 14 L2.5 9.4 L9.1 8.6 Z";
            public const string Bolt = "M13 2 L4 14 H11 L10 22 L20 10 H13 Z";
            public const string Reset = "M3 12 A9 9 0 1 0 6 5.3 L3 8 M3 3 V8 H8";
            public const string Trash = "M4 7 H20 M10 11 V17 M14 11 V17 M6 7 L7 20 H17 L18 7 M9 7 V4 H15 V7";
            public const string Save = "M5 3 H17 L20 6 V20 H5 Z M8 3 V9 H15 V3 M8 14 H17 V20 H8 Z";
            public const string Folder = "M3 6 H10 L12 8 H21 V19 H3 Z";
            public const string Gamepad = "M6 9 H18 A4 4 0 0 1 22 13 V15 A3 3 0 0 1 17 17 L15 15 H9 L7 17 A3 3 0 0 1 2 15 V13 A4 4 0 0 1 6 9 Z M7 12 V14 M6 13 H8 M16 12 H16.01 M18 14 H18.01";
            public const string Sliders = "M4 7 H20 M4 12 H20 M4 17 H20 M8 5 V9 M15 10 V14 M11 15 V19";
            public const string Gauge = "M4 17 A8 8 0 1 1 20 17 M12 17 L16 11";
            public const string Diamond = "M6 4 H18 L22 10 L12 21 L2 10 Z M2 10 H22";
            public const string Crown = "M3 18 L5 7 L10 12 L12 6 L14 12 L19 7 L21 18 Z";
            public const string Globe = "M12 2 A10 10 0 1 0 12 22 A10 10 0 1 0 12 2 M2 12 H22 M12 2 A15 15 0 0 1 12 22 A15 15 0 0 1 12 2";
            public const string Play = "M6 4 L20 12 L6 20 Z";
            public const string Check = "M5 12.5 L10 17.5 L19 7";
            public const string Target = "M12 3 A9 9 0 1 0 12 21 A9 9 0 1 0 12 3 M12 8 A4 4 0 1 0 12 16 A4 4 0 1 0 12 8 M12 2 V5 M12 19 V22 M2 12 H5 M19 12 H22";
            public const string Layers = "M12 3 L21 8 L12 13 L3 8 Z M3 13 L12 18 L21 13 M3 17 L12 22 L21 17";
            public const string Spark = "M12 3 C15 7 19 9 19 13 A7 7 0 1 1 5 13 C5 9 9 7 12 3 Z";
        }
    }
}
