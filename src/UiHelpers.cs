using System;
using System.Collections.Generic;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace RobocopyGUI
{
    internal static class UiHelpers
    {
        // Palette (Modern Windows 11 Light Theme + Dark Console)
        public static readonly SolidColorBrush BgWindow = BrushFromHex("#F3F6FA");
        public static readonly SolidColorBrush BgCard = BrushFromHex("#FFFFFF");
        public static readonly SolidColorBrush BgCardAlt = BrushFromHex("#F8FAFC");
        public static readonly SolidColorBrush BgDangerCard = BrushFromHex("#FEF2F2");
        public static readonly SolidColorBrush BgWarningBanner = BrushFromHex("#FFFBEB");
        public static readonly SolidColorBrush BgConsole = BrushFromHex("#0F172A");

        public static readonly SolidColorBrush BorderSubtle = BrushFromHex("#E2E8F0");
        public static readonly SolidColorBrush BorderDanger = BrushFromHex("#FECACA");
        public static readonly SolidColorBrush BorderWarning = BrushFromHex("#FDE68A");

        public static readonly SolidColorBrush TextPrimary = BrushFromHex("#0F172A");
        public static readonly SolidColorBrush TextSecondary = BrushFromHex("#475569");
        public static readonly SolidColorBrush TextMuted = BrushFromHex("#64748B");
        public static readonly SolidColorBrush TextDanger = BrushFromHex("#B91C1C");
        public static readonly SolidColorBrush TextWarning = BrushFromHex("#92400E");

        public static readonly SolidColorBrush AccentBlue = BrushFromHex("#1D4ED8");
        public static readonly SolidColorBrush AccentBlueHover = BrushFromHex("#1E40AF");
        public static readonly SolidColorBrush AccentTeal = BrushFromHex("#0F766E");
        public static readonly SolidColorBrush AccentGreen = BrushFromHex("#15803D");
        public static readonly SolidColorBrush AccentAmber = BrushFromHex("#D97706");
        public static readonly SolidColorBrush AccentRed = BrushFromHex("#DC2626");
        public static readonly SolidColorBrush AccentSlate = BrushFromHex("#334155");

        public static SolidColorBrush BrushFromHex(string hex)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }

        public static bool IsRunningAsAdmin()
        {
            try
            {
                using (var identity = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static ResourceDictionary CreateAppResources()
        {
            string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
    <Style TargetType='Button' x:Key='ModernButton'>
        <Setter Property='Padding' Value='12,7'/>
        <Setter Property='FontSize' Value='13'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='BorderBrush' Value='#CBD5E1'/>
        <Setter Property='Background' Value='#FFFFFF'/>
        <Setter Property='Foreground' Value='#0F172A'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='border'
                            Background='{TemplateBinding Background}'
                            BorderBrush='{TemplateBinding BorderBrush}'
                            BorderThickness='{TemplateBinding BorderThickness}'
                            CornerRadius='6'
                            Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='border' Property='Opacity' Value='0.90'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='border' Property='Opacity' Value='0.78'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='border' Property='Opacity' Value='0.42'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType='TextBox' x:Key='ModernTextBox'>
        <Setter Property='Padding' Value='8,5'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Background' Value='#FFFFFF'/>
        <Setter Property='Foreground' Value='#0F172A'/>
        <Setter Property='BorderBrush' Value='#CBD5E1'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='VerticalContentAlignment' Value='Center'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='TextBox'>
                    <Border x:Name='border'
                            Background='{TemplateBinding Background}'
                            BorderBrush='{TemplateBinding BorderBrush}'
                            BorderThickness='{TemplateBinding BorderThickness}'
                            CornerRadius='5'>
                        <ScrollViewer x:Name='PART_ContentHost' Margin='2,0'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsKeyboardFocused' Value='True'>
                            <Setter TargetName='border' Property='BorderBrush' Value='#2563EB'/>
                            <Setter TargetName='border' Property='BorderThickness' Value='1.5'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='border' Property='Background' Value='#F1F5F9'/>
                            <Setter Property='Foreground' Value='#94A3B8'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType='CheckBox' x:Key='OptionCheckBox'>
        <Setter Property='Margin' Value='0,3,8,3'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Foreground' Value='#1E293B'/>
        <Setter Property='VerticalContentAlignment' Value='Center'/>
        <Setter Property='Cursor' Value='Hand'/>
    </Style>

    <Style TargetType='TabItem' x:Key='ModernTabItem'>
        <Setter Property='Padding' Value='14,8'/>
        <Setter Property='FontSize' Value='13'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='Foreground' Value='#475569'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='TabItem'>
                    <Border x:Name='tabBorder'
                            Background='Transparent'
                            BorderBrush='Transparent'
                            BorderThickness='0,0,0,2.5'
                            Padding='{TemplateBinding Padding}'
                            Margin='0,0,4,0'>
                        <ContentPresenter ContentSource='Header' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsSelected' Value='True'>
                            <Setter TargetName='tabBorder' Property='BorderBrush' Value='#1D4ED8'/>
                            <Setter TargetName='tabBorder' Property='Background' Value='#EFF6FF'/>
                            <Setter Property='Foreground' Value='#1D4ED8'/>
                        </Trigger>
                        <MultiTrigger>
                            <MultiTrigger.Conditions>
                                <Condition Property='IsMouseOver' Value='True'/>
                                <Condition Property='IsSelected' Value='False'/>
                            </MultiTrigger.Conditions>
                            <Setter TargetName='tabBorder' Property='Background' Value='#F1F5F9'/>
                            <Setter Property='Foreground' Value='#0F172A'/>
                        </MultiTrigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType='ToolTip'>
        <Setter Property='Background' Value='#1E293B'/>
        <Setter Property='Foreground' Value='#F8FAFC'/>
        <Setter Property='BorderBrush' Value='#334155'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='Padding' Value='10,6'/>
        <Setter Property='FontSize' Value='12'/>
        <Setter Property='MaxWidth' Value='380'/>
    </Style>
</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        public static Button CreateStyledButton(string text, SolidColorBrush bg, SolidColorBrush fg, Style baseStyle, string tooltip, double minWidth)
        {
            var btn = new Button
            {
                Content = text,
                Style = baseStyle,
                MinWidth = minWidth,
                ToolTip = string.IsNullOrEmpty(tooltip) ? null : CreateTooltip(tooltip)
            };
            if (bg != null)
            {
                btn.Background = bg;
                btn.BorderBrush = bg;
            }
            if (fg != null) btn.Foreground = fg;
            return btn;
        }

        public static ToolTip CreateTooltip(string text)
        {
            return new ToolTip
            {
                Content = new TextBlock
                {
                    Text = text,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 360
                }
            };
        }

        public static Border CreateCard(string title, string subtitle, UIElement content, bool isDanger)
        {
            var stack = new StackPanel();
            if (!string.IsNullOrEmpty(title))
            {
                var header = new TextBlock
                {
                    Text = title,
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = isDanger ? TextDanger : TextPrimary,
                    Margin = new Thickness(0, 0, 0, string.IsNullOrEmpty(subtitle) ? 8 : 2)
                };
                stack.Children.Add(header);
            }
            if (!string.IsNullOrEmpty(subtitle))
            {
                var sub = new TextBlock
                {
                    Text = subtitle,
                    FontSize = 11.5,
                    Foreground = isDanger ? TextDanger : TextMuted,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                stack.Children.Add(sub);
            }
            stack.Children.Add(content);

            return new Border
            {
                Background = isDanger ? BgDangerCard : BgCard,
                BorderBrush = isDanger ? BorderDanger : BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10),
                Child = stack
            };
        }

        public static CheckBox CreateOptionCheckBox(string label, string tooltip, Style style, bool isDanger)
        {
            var cb = new CheckBox
            {
                Content = label,
                Style = style,
                ToolTip = CreateTooltip(tooltip)
            };
            if (isDanger)
            {
                cb.Foreground = TextDanger;
                cb.FontWeight = FontWeights.SemiBold;
            }
            return cb;
        }

        public static StackPanel CreateLabeledInput(string label, TextBox textBox, string tooltip, double inputWidth)
        {
            var sp = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 3, 12, 3),
                VerticalAlignment = VerticalAlignment.Center
            };
            var lbl = new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                Foreground = TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                ToolTip = CreateTooltip(tooltip)
            };
            if (inputWidth > 0) textBox.Width = inputWidth;
            textBox.ToolTip = CreateTooltip(tooltip);
            sp.Children.Add(lbl);
            sp.Children.Add(textBox);
            return sp;
        }

        public static TextBlock CreateBadge(string text, SolidColorBrush bg, SolidColorBrush fg)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = fg,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
    }

    /// <summary>
    /// Confirmation modal when destructive Robocopy flags are active.
    /// Returns: "run", "simulate", or "cancel".
    /// </summary>
    internal class DestructiveConfirmDialog : Window
    {
        public string UserChoice { get; private set; }

        public DestructiveConfirmDialog(Window owner, string source, string destination, List<string> destructiveNotes, string commandPreview, Style buttonStyle)
        {
            UserChoice = "cancel";
            Owner = owner;
            Title = "Confirmación de seguridad — Operación potencialmente destructiva";
            Width = 620;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            Background = UiHelpers.BgWindow;

            var root = new StackPanel { Margin = new Thickness(20) };

            var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            header.Children.Add(new TextBlock
            {
                Text = "⚠️",
                FontSize = 26,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            var headerText = new StackPanel();
            headerText.Children.Add(new TextBlock
            {
                Text = "Atención: esta operación puede eliminar o modificar archivos",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.TextDanger
            });
            headerText.Children.Add(new TextBlock
            {
                Text = "Verifica cuidadosamente el Origen y el Destino antes de continuar.",
                FontSize = 12.5,
                Foreground = UiHelpers.TextSecondary
            });
            header.Children.Add(headerText);
            root.Children.Add(header);

            // Paths summary
            var pathsStack = new StackPanel();
            pathsStack.Children.Add(new TextBlock { Text = "Origen:  " + source, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
            pathsStack.Children.Add(new TextBlock { Text = "Destino: " + destination, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            root.Children.Add(UiHelpers.CreateCard("Rutas afectadas", null, pathsStack, false));

            // Warnings
            var warnStack = new StackPanel();
            foreach (var note in destructiveNotes)
            {
                warnStack.Children.Add(new TextBlock
                {
                    Text = note,
                    Foreground = UiHelpers.TextDanger,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 2)
                });
            }
            root.Children.Add(UiHelpers.CreateCard("Opciones de riesgo activas", null, warnStack, true));

            // Command preview
            var cmdBox = new TextBox
            {
                Text = commandPreview,
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                Background = UiHelpers.BgCardAlt,
                BorderBrush = UiHelpers.BorderSubtle,
                Padding = new Thickness(8),
                MaxHeight = 80,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 0, 0, 14)
            };
            root.Children.Add(cmdBox);

            // Buttons
            var btnPanel = new DockPanel { LastChildFill = false };
            var btnSim = UiHelpers.CreateStyledButton("🔍 Simular primero (/L)", UiHelpers.AccentTeal, Brushes.White, buttonStyle, "Recomendado: muestra exactamente qué ocurriría sin borrar ni copiar nada.", 170);
            btnSim.Click += delegate { UserChoice = "simulate"; DialogResult = true; };
            DockPanel.SetDock(btnSim, Dock.Left);
            btnPanel.Children.Add(btnSim);

            var btnCancel = UiHelpers.CreateStyledButton("Cancelar", Brushes.White, UiHelpers.TextPrimary, buttonStyle, null, 100);
            btnCancel.Margin = new Thickness(8, 0, 0, 0);
            btnCancel.Click += delegate { UserChoice = "cancel"; DialogResult = false; };
            DockPanel.SetDock(btnCancel, Dock.Right);
            btnPanel.Children.Add(btnCancel);

            var btnRun = UiHelpers.CreateStyledButton("Sí, ejecutar ahora", UiHelpers.AccentRed, Brushes.White, buttonStyle, "Ejecutar la operación real inmediatamente.", 150);
            btnRun.Click += delegate { UserChoice = "run"; DialogResult = true; };
            DockPanel.SetDock(btnRun, Dock.Right);
            btnPanel.Children.Add(btnRun);

            root.Children.Add(btnPanel);
            Content = root;
        }
    }
}
