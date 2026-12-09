#!/usr/bin/env python3
"""Converts upstream's WPF MainWindow.xaml into this port's Avalonia MainWindow.axaml.

Usage:
    git show upstream/main:MirrorsEdgeTweaks/MainWindow.xaml > /tmp/MainWindow.xaml
    python3 tools/convert-mainwindow.py /tmp/MainWindow.xaml MirrorsEdgeTweaks/MainWindow.axaml

Each rewrite fails loudly when its pattern no longer matches, so upstream layout changes
that need a new rule show up instead of slipping through.
"""
import re, sys
src, dst = sys.argv[1], sys.argv[2]
s = open(src, encoding='utf-8-sig').read()

def sub(pattern, repl, flags=re.S, count=0, expect=True):
    global s
    new, n = re.subn(pattern, repl, s, count=count, flags=flags)
    if expect and n == 0:
        raise SystemExit(f'no match: {pattern[:80]}')
    s = new

# --- Window header
sub(r'<Window x:Class="MirrorsEdgeTweaks.MainWindow".*?WindowStartupLocation="CenterScreen">',
'''<Window x:Class="MirrorsEdgeTweaks.MainWindow"
        xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:vm="using:MirrorsEdgeTweaks.ViewModels"
        xmlns:helpers="using:MirrorsEdgeTweaks.Helpers"
        xmlns:controls="using:MirrorsEdgeTweaks.Controls"
        xmlns:mi="using:Material.Icons.Avalonia"
        xmlns:dialogHost="using:DialogHostAvalonia"
        xmlns:behaviors="using:MirrorsEdgeTweaks.Behaviors"
        mc:Ignorable="d"
        x:DataType="vm:MainViewModel"
        Background="{DynamicResource MaterialPaperBrush}"
        Foreground="{DynamicResource MaterialBodyBrush}"
        Title="Mirror's Edge Tweaks"
        Height="800" Width="650"
        Icon="/Icon.ico"
        CanResize="False"
        WindowStartupLocation="CenterScreen">''')

# --- Window resources: keybind row template (TextBox + overlay button replaces the WPF event trigger)
sub(r'<DataTemplate x:Key="KeybindRowTemplate">.*?</DataTemplate>',
'''<DataTemplate x:Key="KeybindRowTemplate" x:DataType="vm:KeybindEntryViewModel">
            <Grid Margin="0,15,0,0">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="190"/>
                    <ColumnDefinition Width="*"/>
                    <ColumnDefinition Width="Auto"/>
                </Grid.ColumnDefinitions>
                <TextBlock Grid.Column="0" Text="{Binding Label}" VerticalAlignment="Center"
                           FontWeight="Bold" Margin="0,0,20,0"/>
                <TextBox Grid.Column="1" Text="{Binding DisplayKey, Mode=OneWay}"
                         VerticalAlignment="Center"
                         PlaceholderText="Click to set keybind"
                         IsReadOnly="True"
                         Focusable="False"
                         IsHitTestVisible="False"/>
                <!-- Clicking anywhere on the key box starts capturing a keybind. -->
                <Button Grid.Column="1" Classes="hitOverlay" Command="{Binding CaptureCommand}"/>
                <Button Grid.Column="2" Theme="{StaticResource MaterialIconButton}"
                        Margin="5,0,0,0"
                        Command="{Binding ShowInfoCommand}">
                    <mi:MaterialIcon Kind="Information" />
                </Button>
            </Grid>
        </DataTemplate>''')
sub(r'<DataTemplate x:Key="SoftimerSettingRowTemplate">', '<DataTemplate x:Key="SoftimerSettingRowTemplate" x:DataType="vm:SoftimerSettingEntryViewModel">')
sub(r'\s*<Style x:Key="DependentSettingNote".*?</Style>', '')

# --- Blurred content while the game runs
sub(r'<Grid x:Name="ContentRoot">', '<Grid x:Name="ContentRoot" Classes.blurred="{Binding GameStatus.IsGameRunning}">')
sub(r'\s*<Grid.Style>\s*<Style TargetType="Grid">.*?</Grid.Style>', '')

# --- DialogHost
sub(r'<materialDesign:DialogHost Identifier="RootDialog" IsRestoreFocusDisabled="True">\s*<Grid Margin="10">',
    '''<!-- Dialogs draw inside the window here, unlike WPF's popups, so busy work disables the content and not the window,
         which keeps dialogs shown during that work clickable. -->
    <!-- MaterialDesign dims the window behind a dialog with 56% black. -->
    <dialogHost:DialogHost Identifier="RootDialog" OverlayBackground="#8F000000">
    <Grid Margin="10" IsEnabled="{Binding GameStatus.IsUiEnabled}">''')
sub(r'</materialDesign:DialogHost>', '</dialogHost:DialogHost>')

# --- Tab control item styles move into App.axaml
sub(r'\s*<TabControl.Resources>.*?</TabControl.Resources>', '')

# --- Scroll viewer styles, smooth scroll behaviour and fade overlays
sub(r'\s*<ScrollViewer.Style>.*?</ScrollViewer.Style>', '')
sub(r'behaviors:SmoothScrollBehavior\.SmoothScroll="True"', 'behaviors:SmoothScroll.IsEnabled="True"')
sub(r'behaviors:SmoothScrollBehavior\.FadeEdges="True"', 'behaviors:SmoothScroll.FadeEdges="True"')
# Fade overlays: the WPF DataTrigger animation becomes a style class with an opacity transition.
sub(r'Style="\{StaticResource FadeOverlayRectStyle\}"\s*Tag="\{Binding ElementName=(\w+), Path=\(behaviors:SmoothScrollBehavior\.(ShowTopFade|ShowBottomFade)\)\}"',
    r'Classes="fadeOverlay" Classes.visible="{Binding #\1.(behaviors:SmoothScroll.\2)}"')
sub(r'<LinearGradientBrush StartPoint="0,0" EndPoint="0,1">', '<LinearGradientBrush StartPoint="0%,0%" EndPoint="0%,100%">')

# --- Status bar
sub(r'<StatusBar Grid.Row="4" BorderThickness="0">\s*<StatusBarItem VerticalAlignment="Center">(.*?)</StatusBarItem>\s*<StatusBarItem HorizontalAlignment="Right" VerticalAlignment="Center">(.*?)</StatusBarItem>\s*</StatusBar>',
    r'<DockPanel Grid.Row="4" Margin="5,0">\n            <StackPanel DockPanel.Dock="Right" VerticalAlignment="Center">\2</StackPanel>\n            <StackPanel VerticalAlignment="Center">\1</StackPanel>\n        </DockPanel>')

# --- Lock overlay
sub(r'<Border Panel.ZIndex="1000"', '<Border ZIndex="1000"')
sub(r'<DropShadowEffect Color="Black" BlurRadius="8" ShadowDepth="0" Opacity="0.5"/>', '<DropShadowDirectionEffect Color="Black" BlurRadius="8" ShadowDepth="0" Opacity="0.5"/>')

# --- Separator in the header row is vertical
sub(r'<Separator Style="\{StaticResource MaterialDesignLightSeparator\}" Margin="16,0"/>',
    '<Rectangle Width="1" Margin="16,2" Fill="{DynamicResource MaterialDividerBrush}"/>')

# --- Resolution combo box
sub(r'ItemsSource="\{Binding Graphics.Resolutions\}"\s*DisplayMemberPath="DisplayText"',
    'ItemsSource="{Binding Graphics.Resolutions}"\n                                          DisplayMemberBinding="{Binding DisplayText, x:DataType=helpers:ResolutionHelper+Resolution}"')

# --- Icons
sub(r'materialDesign:PackIcon', 'mi:MaterialIcon')
# The Material.Avalonia icon button leaves an unsized icon very small, so info icons get the size they have upstream.
sub(r'<mi:MaterialIcon Kind="Information" />', '<mi:MaterialIcon Kind="Information" Classes="info" />')
# The FOV info button sits in a row only as tall as the Apply button, so less padding leaves room for its icon.
sub(r'(VerticalAlignment="Center"\s*Command="\{Binding Graphics.ShowInfoCommand\}" CommandParameter="Fov")', r'Padding="4" \1')

# --- Styles to themes and classes
sub(r'\s*Style="\{StaticResource MaterialDesign(ComboBox|TextBox|RaisedButton)\}"', '')
sub(r'Style="\{StaticResource MaterialDesignIconButton\}"', 'Theme="{StaticResource MaterialIconButton}"')
sub(r'Style="\{StaticResource MaterialDesignOutlinedButton\}"', 'Theme="{StaticResource MaterialOutlineButton}"')
sub(r'Style="\{StaticResource MaterialDesignFlatButton\}"', 'Theme="{StaticResource MaterialFlatButton}"')
sub(r'Style="\{StaticResource CompactInlineInfoButton\}"', 'Classes="compactInfo"')
sub(r'\s*Style="\{StaticResource MaterialDesignDarkSeparator\}"', '')
sub(r'Style="\{StaticResource SectionExpander\}"', 'Classes="section"')
sub(r'Style="\{StaticResource SubSectionExpander\}"', 'Classes="subsection"')
sub(r'Style="\{StaticResource SectionExpanderHeaderText\}"', 'Classes="sectionHeader"')
sub(r'Style="\{StaticResource SubSectionExpanderHeaderText\}"', 'Classes="subsectionHeader"')
sub(r'Style="\{StaticResource DependentSettingNote\}"', 'Classes="dependentNote"')

# --- Resource keys
for a, b in [('MaterialDesignDivider', 'MaterialDividerBrush'), ('MaterialDesignCardBackground', 'MaterialCardBackgroundBrush'),
             ('MaterialDesignBodyLight', 'MaterialBodyLightBrush'), ('MaterialDesignBody}', 'MaterialBodyBrush}')]:
    s = s.replace(a, b)

# --- Attributes
sub(r'materialDesign:HintAssist.Hint=', 'PlaceholderText=')
# TextElement.Foreground is an attached property in Avalonia too.
sub(r'ToolTipService.ShowOnDisabled=', 'ToolTip.ShowOnDisabled=')
sub(r' ToolTip="', ' ToolTip.Tip="')
sub(r'Visibility="\{Binding ([\w.]+), Converter=\{StaticResource BoolToVis\}\}"', r'IsVisible="{Binding \1}"')
sub(r'Visibility="\{Binding ([\w.]+), Converter=\{StaticResource DisabledIndexToVis\}\}"', r'IsVisible="{Binding \1, Converter={StaticResource DisabledIndex}}"')
sub(r'UpdateSourceTrigger=PropertyChanged', 'UpdateSourceTrigger=PropertyChanged', expect=False)

leftover = re.findall(r'materialDesign:|SmoothScrollBehavior|\bb:|\sVisibility=|StaticResource MaterialDesign|\sStyle="', s)
if leftover:
    print('LEFTOVER', sorted(set(leftover)))
open(dst, 'w', encoding='utf-8').write(s)
