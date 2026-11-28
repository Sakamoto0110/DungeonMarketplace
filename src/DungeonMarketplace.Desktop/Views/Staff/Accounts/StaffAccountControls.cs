using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace DungeonMarketplace.Desktop;

/// <summary>Local account selectors: amber surfaces and full-size touch/focus targets.</summary>
internal static class StaffAccountControls
{
    internal static readonly Style RoleChoice = (Style)XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="RadioButton">
          <Setter Property="MinHeight" Value="44"/><Setter Property="Padding" Value="12,10"/><Setter Property="Margin" Value="0,0,8,8"/>
          <Setter Property="Background" Value="#23170B"/><Setter Property="Foreground" Value="#F6E4C3"/><Setter Property="BorderBrush" Value="#997138"/><Setter Property="BorderThickness" Value="1"/>
          <Setter Property="FontSize" Value="16"/><Setter Property="VerticalContentAlignment" Value="Center"/>
          <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="RadioButton">
            <Border x:Name="Surface" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="6" Padding="{TemplateBinding Padding}">
              <ContentPresenter HorizontalAlignment="Left" VerticalAlignment="Center" RecognizesAccessKey="True"/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsChecked" Value="True"><Setter TargetName="Surface" Property="Background" Value="#5A3B13"/><Setter TargetName="Surface" Property="BorderBrush" Value="#E9AC41"/></Trigger>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Surface" Property="BorderBrush" Value="#EDC67D"/></Trigger>
              <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Surface" Property="BorderThickness" Value="2"/><Setter TargetName="Surface" Property="BorderBrush" Value="#FFE1A5"/></Trigger>
              <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Surface" Property="Opacity" Value="0.55"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate></Setter.Value></Setter>
        </Style>
        """);
    internal static readonly Style CreditEntry = (Style)XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ListBoxItem">
          <Setter Property="MinHeight" Value="44"/><Setter Property="Padding" Value="10"/><Setter Property="HorizontalContentAlignment" Value="Stretch"/>
          <Setter Property="Background" Value="#23170B"/><Setter Property="Foreground" Value="#F6E4C3"/>
          <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ListBoxItem">
            <Border x:Name="Surface" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}" BorderBrush="#815420" BorderThickness="0,0,0,1"><ContentPresenter/></Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsSelected" Value="True"><Setter TargetName="Surface" Property="Background" Value="#5A3B13"/></Trigger>
              <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Surface" Property="BorderBrush" Value="#FFE1A5"/><Setter TargetName="Surface" Property="BorderThickness" Value="1"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate></Setter.Value></Setter>
        </Style>
        """);
}
