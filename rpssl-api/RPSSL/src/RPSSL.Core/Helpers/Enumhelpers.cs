using System.ComponentModel;

namespace RPSSL.Core.Helpers;

public static class Enumhelpers
{
    extension(Enum enumValue)
    {
        public bool TryGetDescription(out string description)
        {
            var fi = enumValue
                         .GetType()
                         .GetField(enumValue.ToString()) 
                     ?? throw new InvalidOperationException();

            var attributes = fi.GetCustomAttributes(typeof(DescriptionAttribute), false) as DescriptionAttribute[];
            description = string.Empty;

            if (attributes is not { Length: > 0 })
            {
                return false;
            }
            
            description = attributes[0].Description;
            return true;

        }
    }
}