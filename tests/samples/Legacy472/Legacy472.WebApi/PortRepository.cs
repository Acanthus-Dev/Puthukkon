using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;

namespace Legacy472.WebApi
{
    public class PortRepository
    {
        private static readonly Dictionary<int, Port> Cache = new Dictionary<int, Port>();
        private static readonly object CacheLock = new object();

        public Port Find(int id)
        {
            lock (CacheLock)
            {
                Port port;
                if (!Cache.TryGetValue(id, out port))
                {
                    port = Load(id);
                    Cache.Add(id, port);
                }

                return port;
            }
        }

        public List<Port> Search(string country)
        {
            var ports = new List<Port>();
            var connectionString = ConfigurationManager.ConnectionStrings["Ports"].ConnectionString;
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT Id, Name, Country FROM Port WHERE Country = '" + country + "'", connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var port = new Port();
                        port.Id = (int)reader["Id"];
                        port.Name = (string)reader["Name"];
                        port.Country = (string)reader["Country"];
                        ports.Add(port);
                    }
                }
            }

            return ports;
        }

        private static Port Load(int id)
        {
            return new Port { Id = id, Name = "Port " + id, Country = ConfigurationManager.AppSettings["DefaultCountry"] ?? "NL" };
        }
    }
}
