using System;
using System.Text.RegularExpressions;

namespace OcrPostProcessor
{
    // Modelo de datos para la factura extraída
    public record InvoiceData(string InvoiceNumber, DateTime Date, decimal TotalAmount);

    class Program
    {
        static void Main(string[] args)
        {
            string rawOcrText = @"
                COMPANY INC.
                INVOICE NRO: INV-2O26-89A  
                Client: Gianfranco
                Due Date:   15/O3/2026
                =========================
                Items:
                1x Software License
                
                TOTAL DUE:  $ 1,5OO.50
                Thank you for your business.
            ";

            Console.WriteLine("--- Texto Crudo del OCR ---");
            Console.WriteLine(rawOcrText);

            try
            {
                InvoiceData parsedInvoice = ParseInvoice(rawOcrText);
                
                Console.WriteLine("\n--- Datos Extraídos y Limpios ---");
                Console.WriteLine($"Número de Factura : {parsedInvoice.InvoiceNumber}");
                Console.WriteLine($"Fecha             : {parsedInvoice.Date:yyyy-MM-dd}");
                Console.WriteLine($"Total a Pagar     : USD {parsedInvoice.TotalAmount}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nError procesando el documento: {ex.Message}");
            }
        }

        static InvoiceData ParseInvoice(string text)
        {
            // 1. Extraer Número de Factura 
            var invoiceRegex = new Regex(@"(?<=INVOICE NRO:\s*)(?<invoiceId>[A-Z0-9-]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            string rawInvoiceId = invoiceRegex.Match(text).Groups["invoiceId"].Value;
            
            // Limpieza 
            string cleanInvoiceId = rawInvoiceId.Replace("O", "0");


            // 2. Extraer Fecha
            var dateRegex = new Regex(@"(?<day>\d{2})/(?<month>[0-9O]{2})/(?<year>\d{4})", RegexOptions.Compiled);
            var dateMatch = dateRegex.Match(text);
            
            if (!dateMatch.Success) throw new Exception("No se pudo localizar la fecha.");
            
            // Limpieza para la fecha
            int day = int.Parse(dateMatch.Groups["day"].Value);
            int month = int.Parse(dateMatch.Groups["month"].Value.Replace("O", "0"));
            int year = int.Parse(dateMatch.Groups["year"].Value);
            DateTime invoiceDate = new DateTime(year, month, day);


            // 3. Extraer Monto Total 
            var amountRegex = new Regex(@"(?<=TOTAL DUE:\s*\$\s*)(?<amount>[0-9O,]+(?:\.\d{2})?)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            string rawAmount = amountRegex.Match(text).Groups["amount"].Value;
            
            // Limpieza OCR: Quitar comas y arreglar la 'O'
            string cleanAmount = rawAmount.Replace("O", "0").Replace(",", "");
            decimal totalAmount = decimal.Parse(cleanAmount, System.Globalization.CultureInfo.InvariantCulture);

            return new InvoiceData(cleanInvoiceId, invoiceDate, totalAmount);
        }
    }
}