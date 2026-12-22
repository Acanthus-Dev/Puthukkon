using System;

namespace Legacy472.WebApi
{
    public class Port
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Country { get; set; }
    }

    public static class PortValidator
    {
        // Must stay silent on .NET Framework: ThrowIfNull does not exist there.
        public static void Validate(Port port)
        {
            if (port == null)
            {
                throw new ArgumentNullException(nameof(port));
            }

            if (string.IsNullOrEmpty(port.Name))
            {
                throw new ArgumentException("A port needs a name.", nameof(port));
            }
        }
    }
}
