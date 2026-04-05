using System;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public static class Conexion
    {
        // AQUÍ VIVE TU CONEXIÓN MAESTRA
        // Cambia "localhost" por tu servidor como lo has venido haciendo
        public static string CadenaConexion = "Server=.; Database=POS_DB; Integrated Security=True; TrustServerCertificate=True;";
        // Esta función nos entregará una conexión lista para usar en cualquier pantalla
        public static SqlConnection ObtenerConexion()
        {
            return new SqlConnection(CadenaConexion);
        }
    }
}