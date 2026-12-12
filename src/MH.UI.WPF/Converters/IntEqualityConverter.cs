using System.Windows.Data;

namespace MH.UI.WPF.Converters;

public class IntEqualityConverter : BaseConverter {
  private static readonly object _lock = new();
  private static IntEqualityConverter? _isEqual;
  private static IntEqualityConverter? _isNotEqual;
  private static IntEqualityConverter? _isGreaterThan;
  private static IntEqualityConverter? _isGreaterOrEqual;
  private static IntEqualityConverter? _isLessThan;
  private static IntEqualityConverter? _isLessOrEqual;

  public static IntEqualityConverter IsEqual {
    get {
      lock (_lock) {
        return _isEqual ??= new() { DoIsEqual = true };
      }
    }
  }

  public static IntEqualityConverter IsNotEqual {
    get {
      lock (_lock) {
        return _isNotEqual ??= new() { DoIsNotEqual = true };
      }
    }
  }

  public static IntEqualityConverter IsGreaterThan {
    get {
      lock (_lock) {
        return _isGreaterThan ??= new() { DoIsGreaterThan = true };
      }
    }
  }

  public static IntEqualityConverter IsGreaterOrEqual {
    get {
      lock (_lock) {
        return _isGreaterOrEqual ??= new() { DoIsGreaterOrEqual = true };
      }
    }
  }

  public static IntEqualityConverter IsLessThan {
    get {
      lock (_lock) {
        return _isLessThan ??= new() { DoIsLessThan = true };
      }
    }
  }

  public static IntEqualityConverter IsLessOrEqual {
    get {
      lock (_lock) {
        return _isLessOrEqual ??= new() { DoIsLessOrEqual = true };
      }
    }
  }

  public bool DoIsEqual { get; init; }
  public bool DoIsNotEqual { get; init; }
  public bool DoIsGreaterThan { get; init; }
  public bool DoIsGreaterOrEqual { get; init; }
  public bool DoIsLessThan { get; init; }
  public bool DoIsLessOrEqual { get; init; }

  public override object? Convert(object? value, object? parameter) {
    if (value is not int v || !int.TryParse(parameter?.ToString(), out int p))
      return Binding.DoNothing;

    if (DoIsEqual) return v == p;
    if (DoIsNotEqual) return v != p;
    if (DoIsGreaterThan) return v > p;
    if (DoIsGreaterOrEqual) return v >= p;
    if (DoIsLessThan) return v < p;
    if (DoIsLessOrEqual) return v <= p;

    return Binding.DoNothing;
  }
}