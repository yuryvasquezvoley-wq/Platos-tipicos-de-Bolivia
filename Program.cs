
using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using System.Speech.Synthesis;

namespace CalculadoraEstadistica
{
    class Program
    {
        static void Main(string[] args)
        {
            InicializarBaseDatos();
            string opcion = "";

            while (opcion != "4")
            {
                Console.Clear();

                Console.WriteLine("==================================");
                Console.WriteLine("   CALCULADORA ESTADISTICA");
                Console.WriteLine("==================================");
                Console.WriteLine("1. Tabla cualitativa nominal");
                Console.WriteLine("2. Tabla cualitativa ordinal");
                Console.WriteLine("3. Ver tablas guardadas");
                Console.WriteLine("4. Salir");
                Console.Write("\nSeleccione una opcion: ");

                opcion = Console.ReadLine() ?? "";

                switch (opcion)
                {
                    case "1":
                        CrearTabla(false);
                        break;

                    case "2":
                        CrearTabla(true);
                        break;

                    case "3":
                        VerTablasGuardadas();
                        break;

                    case "4":
                        Console.WriteLine("Programa finalizado.");
                        break;

                    default:
                        Console.WriteLine("Opcion incorrecta.");
                        Pausa();
                        break;
                }
            }
        }

        static void CrearTabla(bool ordinal)
        {
            Console.Clear();

            Console.WriteLine(ordinal
                ? "TABLA CUALITATIVA ORDINAL"
                : "TABLA CUALITATIVA NOMINAL");

            Console.WriteLine("----------------------------------");

            int cantidad = LeerPositivo(
                "Cuantas categorias desea ingresar?: ");

            List<string> categorias = new List<string>();
            List<int> fi = new List<int>();

            // Ingresar categorias
            for (int i = 0; i < cantidad; i++)
            {
                string categoria;

                do
                {
                    Console.Write("Nombre de la categoria " +
                        (i + 1) + ": ");

                    categoria = (Console.ReadLine() ?? "").Trim();

                    if (categoria == "")
                        Console.WriteLine("No puede estar vacia.");

                } while (categoria == "");

                categorias.Add(categoria);
            }

            if (ordinal)
            {
                Console.WriteLine(
                    "\nRecuerda: las categorias deben estar ordenadas");
                Console.WriteLine(
                    "de menor a mayor segun la caracteristica.");
            }

            Console.WriteLine(
                "\nAhora ingresa cuantas personas eligieron cada categoria.");

            int total = 0;

            // Ingresar frecuencias absolutas
            for (int i = 0; i < categorias.Count; i++)
            {
                int frecuencia = LeerNoNegativo(
                    categorias[i] + ": ");

                fi.Add(frecuencia);
                total += frecuencia;
            }

            if (total == 0)
            {
                Console.WriteLine(
                    "\nEl total debe ser mayor que cero.");
                Pausa();
                return;
            }

            long tablaId = GuardarTabla(categorias, fi, total, ordinal);
            MostrarTabla(categorias, fi, total, ordinal);
            MostrarGrafico(categorias, fi, total);
            string analisis = CrearAnalisis(categorias, fi, total, ordinal);
            Console.WriteLine("\nANALISIS Y RECOMENDACION");
            Console.WriteLine(analisis);
            Console.WriteLine($"\nTabla guardada en la base de datos (registro #{tablaId}).");
            Console.Write("\n¿Deseas escuchar el análisis? (S/N): ");
            if (Console.ReadLine()?.Trim().Equals("S", StringComparison.OrdinalIgnoreCase) == true)
                Hablar(analisis);
            Pausa();
        }

        static void MostrarGrafico(List<string> categorias, List<int> frecuencias, int total)
        {
            Console.WriteLine("\nGRAFICO DE BARRAS (frecuencia y porcentaje)");
            int maximo = frecuencias.Max();
            int ancho = 30;
            for (int i = 0; i < categorias.Count; i++)
            {
                int barras = maximo == 0 ? 0 : (int)Math.Round((double)frecuencias[i] / maximo * ancho);
                double porcentaje = (double)frecuencias[i] / total * 100;
                Console.WriteLine($"{Acortar(categorias[i], 14),-14} | {new string('█', barras)} {frecuencias[i]} ({porcentaje:F1}%)");
            }
        }

        static string CrearAnalisis(List<string> categorias, List<int> frecuencias, int total, bool ordinal)
        {
            int mayor = frecuencias.Max();
            int menor = frecuencias.Min();
            int indiceMayor = frecuencias.IndexOf(mayor);
            int indiceMenor = frecuencias.IndexOf(menor);
            double porcentajeMayor = (double)mayor / total * 100;
            string resumen = $"Se analizaron {total} respuestas distribuidas en {categorias.Count} categorías. " +
                $"La categoría más frecuente es {categorias[indiceMayor]}, con {mayor} respuestas ({porcentajeMayor:F1}%).";

            if (mayor == menor)
                resumen += " Todas las categorías tienen la misma frecuencia, por lo que la distribución es uniforme.";
            else
                resumen += $" La menos frecuente es {categorias[indiceMenor]}, con {menor} respuestas. " +
                    (porcentajeMayor >= 70 ? "Hay una concentración marcada en la categoría principal." :
                     porcentajeMayor >= 40 ? "La categoría principal destaca, aunque las respuestas también se reparten entre las demás." :
                     "Ninguna categoría concentra la mayoría de las respuestas.");

            resumen += ordinal
                ? " Como las categorías son ordinales, revisa también cómo cambian las frecuencias al avanzar de menor a mayor."
                : " Como las categorías son nominales, compara sus frecuencias sin interpretarlas como un orden.";
            resumen += " Recomendación: considera investigar las razones de la categoría menos elegida y compara estos resultados con otra muestra antes de generalizar.";
            return resumen;
        }

        static void Hablar(string texto)
        {
            try
            {
                using var voz = new SpeechSynthesizer();
                var espanol = voz.GetInstalledVoices().FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == "es");
                if (espanol != null) voz.SelectVoice(espanol.VoiceInfo.Name);
                voz.Speak(texto);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"No se pudo iniciar la lectura de voz: {ex.Message}");
            }
        }

        static string CadenaConexion => $"Data Source={Path.Combine(Environment.CurrentDirectory, "estadistica.db")}";

        static void InicializarBaseDatos()
        {
            using var conexion = new SqliteConnection(CadenaConexion);
            conexion.Open();
            using var comando = conexion.CreateCommand();
            comando.CommandText = @"
                CREATE TABLE IF NOT EXISTS Tablas (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Tipo TEXT NOT NULL,
                    Total INTEGER NOT NULL,
                    Fecha TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS Categorias (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TablaId INTEGER NOT NULL,
                    Nombre TEXT NOT NULL,
                    Frecuencia INTEGER NOT NULL,
                    Orden INTEGER NOT NULL,
                    FOREIGN KEY (TablaId) REFERENCES Tablas(Id) ON DELETE CASCADE
                );";
            comando.ExecuteNonQuery();
        }

        static long GuardarTabla(List<string> categorias, List<int> frecuencias, int total, bool ordinal)
        {
            using var conexion = new SqliteConnection(CadenaConexion);
            conexion.Open();
            using var transaccion = conexion.BeginTransaction();
            using var comando = conexion.CreateCommand();
            comando.Transaction = transaccion;
            comando.CommandText = "INSERT INTO Tablas (Tipo, Total, Fecha) VALUES ($tipo, $total, $fecha); SELECT last_insert_rowid();";
            comando.Parameters.AddWithValue("$tipo", ordinal ? "Ordinal" : "Nominal");
            comando.Parameters.AddWithValue("$total", total);
            comando.Parameters.AddWithValue("$fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            long tablaId = (long)comando.ExecuteScalar()!;

            for (int i = 0; i < categorias.Count; i++)
            {
                using var detalle = conexion.CreateCommand();
                detalle.Transaction = transaccion;
                detalle.CommandText = "INSERT INTO Categorias (TablaId, Nombre, Frecuencia, Orden) VALUES ($tabla, $nombre, $frecuencia, $orden)";
                detalle.Parameters.AddWithValue("$tabla", tablaId);
                detalle.Parameters.AddWithValue("$nombre", categorias[i]);
                detalle.Parameters.AddWithValue("$frecuencia", frecuencias[i]);
                detalle.Parameters.AddWithValue("$orden", i + 1);
                detalle.ExecuteNonQuery();
            }
            transaccion.Commit();
            return tablaId;
        }

        static void VerTablasGuardadas()
        {
            Console.Clear();
            Console.WriteLine("HISTORIAL DE TABLAS GUARDADAS");
            Console.WriteLine("----------------------------------");
            using var conexion = new SqliteConnection(CadenaConexion);
            conexion.Open();
            using var comando = conexion.CreateCommand();
            comando.CommandText = "SELECT Id, Tipo, Total, Fecha FROM Tablas ORDER BY Id DESC";
            var registros = new List<(long Id, string Tipo, int Total, string Fecha)>();
            using (var lector = comando.ExecuteReader())
                while (lector.Read()) registros.Add((lector.GetInt64(0), lector.GetString(1), lector.GetInt32(2), lector.GetString(3)));
            bool hayRegistros = false;
            foreach (var registro in registros)
            {
                hayRegistros = true;
                Console.WriteLine($"\n#{registro.Id} | {registro.Tipo} | Total: {registro.Total} | {registro.Fecha}");
                using var detalle = conexion.CreateCommand();
                detalle.CommandText = "SELECT Nombre, Frecuencia FROM Categorias WHERE TablaId = $id ORDER BY Orden";
                detalle.Parameters.AddWithValue("$id", registro.Id);
                using var filas = detalle.ExecuteReader();
                while (filas.Read()) Console.WriteLine($"  {filas.GetString(0)}: {filas.GetInt32(1)}");
            }
            if (!hayRegistros) Console.WriteLine("Aún no hay tablas guardadas.");
            Pausa();
        }

        static void MostrarTabla(
            List<string> categorias,
            List<int> fi,
            int total,
            bool ordinal)
        {
            Console.Clear();

            Console.WriteLine("==============================================");
            Console.WriteLine("             TABLA DE FRECUENCIAS");
            Console.WriteLine("==============================================");

            Console.WriteLine("Tipo: " +
                (ordinal ? "Cualitativa ordinal" :
                           "Cualitativa nominal"));

            Console.WriteLine("Total de datos: " + total);
            Console.WriteLine();

            Console.WriteLine(
                "{0,-18} {1,6} {2,9} {3,10} {4,8}",
                "Categoria", "fi", "hi", "%", "Fi");

            Console.WriteLine(
                new string('-', 56));

            int acumulada = 0;
            double sumaRelativa = 0;
            double sumaPorcentaje = 0;

            for (int i = 0; i < categorias.Count; i++)
            {
                int absoluta = fi[i];

                double relativa = (double)absoluta / total;
                double porcentaje = relativa * 100;

                acumulada += absoluta;
                sumaRelativa += relativa;
                sumaPorcentaje += porcentaje;

                Console.WriteLine(
                    "{0,-18} {1,6} {2,9:F2} {3,9:F2}% {4,8}",
                    Acortar(categorias[i], 18),
                    absoluta,
                    relativa,
                    porcentaje,
                    acumulada);
            }

            Console.WriteLine(
                new string('-', 56));

            Console.WriteLine(
                "{0,-18} {1,6} {2,9:F2} {3,9:F2}% {4,8}",
                "TOTAL",
                total,
                sumaRelativa,
                sumaPorcentaje,
                total);

            Console.WriteLine("\nFORMULAS:");
            Console.WriteLine("fi = cantidad de veces que aparece la categoria");
            Console.WriteLine("hi = fi / total");
            Console.WriteLine("% = hi * 100");
            Console.WriteLine("Fi = suma acumulada de las frecuencias absolutas");

            if (!ordinal)
            {
                Console.WriteLine(
                    "\nNota: en variables nominales, Fi sigue el orden");
                Console.WriteLine(
                    "de ingreso, pero no tiene interpretacion ordinal.");
            }
        }

        static int LeerPositivo(string mensaje)
        {
            int numero;

            while (true)
            {
                Console.Write(mensaje);

                if (int.TryParse(Console.ReadLine(), out numero)
                    && numero > 0)
                {
                    return numero;
                }

                Console.WriteLine(
                    "Ingrese un numero entero mayor que cero.");
            }
        }

        static int LeerNoNegativo(string mensaje)
        {
            int numero;

            while (true)
            {
                Console.Write(mensaje);

                if (int.TryParse(Console.ReadLine(), out numero)
                    && numero >= 0)
                {
                    return numero;
                }

                Console.WriteLine(
                    "Ingrese un numero entero igual o mayor que cero.");
            }
        }

        static string Acortar(string texto, int maximo)
        {
            if (texto.Length <= maximo)
                return texto;

            return texto.Substring(0, maximo - 3) + "...";
        }

        static void Pausa()
        {
            Console.WriteLine(
                "\nPresione ENTER para continuar...");
            Console.ReadLine();
        }
    }
}
