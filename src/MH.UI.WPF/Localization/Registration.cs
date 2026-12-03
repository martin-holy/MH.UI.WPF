using MH.UI.WPF.Controls;

namespace MH.UI.WPF.Localization;

public static class Registration {
  public static void RegisterAll() {
    CustomWindow._loc.Register();
  }
}