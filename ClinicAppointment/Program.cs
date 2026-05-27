using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ClinicAppointmentSystem
{
    class Program
    {
        static string dataFolder = "Data";
        static string recordFile = Path.Combine(dataFolder, "appointments.txt");
        static string auditFile = Path.Combine(dataFolder, "audit.txt");

        static void Main(string[] args)
        {
            InitializeStorage();

            while (true)
            {
                Console.Clear();

                Console.WriteLine("=================================");
                Console.WriteLine("   CLINIC APPOINTMENT SYSTEM");
                Console.WriteLine("=================================");
                Console.WriteLine("1. Add Appointment");
                Console.WriteLine("2. View Appointments");
                Console.WriteLine("3. Search Appointment");
                Console.WriteLine("4. Update Appointment");
                Console.WriteLine("5. Cancel Appointment");
                Console.WriteLine("6. Hard Delete");
                Console.WriteLine("7. Generate Report");
                Console.WriteLine("8. Exit");
                Console.Write("Choice: ");

                string choice = Console.ReadLine();

                try
                {
                    switch (choice)
                    {
                        case "1":
                            AddRecord();
                            break;
                        case "2":
                            ViewRecords();
                            break;
                        case "3":
                            SearchRecord();
                            break;
                        case "4":
                            UpdateRecord();
                            break;
                        case "5":
                            SoftDelete();
                            break;
                        case "6":
                            HardDelete();
                            break;
                        case "7":
                            GenerateReport();
                            break;
                        case "8":
                            Audit("EXIT", "Program Closed");
                            return;
                        default:
                            Console.WriteLine("Invalid choice.");
                            Pause();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Audit("ERROR", ex.Message);
                    Console.WriteLine("Error: " + ex.Message);
                    Pause();
                }
            }
        }

        static void InitializeStorage()
        {
            if (!Directory.Exists(dataFolder))
                Directory.CreateDirectory(dataFolder);

            if (!File.Exists(recordFile))
                File.Create(recordFile).Close();

            if (!File.Exists(auditFile))
                File.Create(auditFile).Close();

            Audit("INIT", "Storage initialized");
        }

        static void AddRecord()
        {
            Console.Clear();

            Console.Write("Patient Name: ");
            string patient = Console.ReadLine();

            Console.Write("Doctor Name: ");
            string doctor = Console.ReadLine();

            Console.Write("Appointment Date: ");
            string appointmentDate = Console.ReadLine();

            Console.Write("Reason for Visit: ");
            string reason = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(patient) ||
                string.IsNullOrWhiteSpace(doctor) ||
                string.IsNullOrWhiteSpace(appointmentDate) ||
                string.IsNullOrWhiteSpace(reason))
            {
                Console.WriteLine("All fields are required.");
                Pause();
                return;
            }

            string id = GenerateId();
            DateTime now = DateTime.Now;

            string checksum = GenerateChecksum(
                id + patient + doctor + appointmentDate + reason);

            string record =
                $"{id}|{patient}|{doctor}|{appointmentDate}|{reason}|{now}|{now}|True|{checksum}";

            File.AppendAllLines(recordFile, new[] { record });

            Audit("ADD", id);

            Console.WriteLine("Appointment added successfully.");
            Pause();
        }

        static void ViewRecords()
        {
            Console.Clear();

            string[] lines = File.ReadAllLines(recordFile);

            Console.WriteLine("ACTIVE APPOINTMENTS\n");

            foreach (string line in lines)
            {
                string[] parts = line.Split('|');

                if (parts.Length >= 9 && parts[7] == "True")
                {
                    Display(parts);
                }
            }

            Audit("READ", "Viewed appointments");
            Pause();
        }

        static void SearchRecord()
        {
            Console.Clear();

            Console.Write("Enter Patient Name: ");
            string keyword = Console.ReadLine().ToLower();

            string[] lines = File.ReadAllLines(recordFile);

            bool found = false;

            foreach (string line in lines)
            {
                string[] parts = line.Split('|');

                if (parts.Length >= 9 &&
                    parts[1].ToLower().Contains(keyword) &&
                    parts[7] == "True")
                {
                    Display(parts);
                    found = true;
                }
            }

            if (!found)
                Console.WriteLine("No matching appointment found.");

            Audit("SEARCH", keyword);
            Pause();
        }

        static void UpdateRecord()
        {
            Console.Clear();

            Console.Write("Enter Record ID: ");
            string id = Console.ReadLine();

            List<string> lines = File.ReadAllLines(recordFile).ToList();

            bool updated = false;

            for (int i = 0; i < lines.Count; i++)
            {
                string[] parts = lines[i].Split('|');

                if (parts[0] == id)
                {
                    Console.Write("New Appointment Date: ");
                    parts[3] = Console.ReadLine();

                    Console.Write("New Reason: ");
                    parts[4] = Console.ReadLine();

                    parts[6] = DateTime.Now.ToString();

                    parts[8] = GenerateChecksum(
                        parts[0] +
                        parts[1] +
                        parts[2] +
                        parts[3] +
                        parts[4]);

                    lines[i] = string.Join("|", parts);

                    updated = true;
                    break;
                }
            }

            if (updated)
            {
                File.WriteAllLines(recordFile, lines);
                Audit("UPDATE", id);
                Console.WriteLine("Appointment updated.");
            }
            else
            {
                Console.WriteLine("Appointment not found.");
            }

            Pause();
        }

        static void SoftDelete()
        {
            Console.Clear();

            Console.Write("Enter Record ID: ");
            string id = Console.ReadLine();

            List<string> lines = File.ReadAllLines(recordFile).ToList();

            bool found = false;

            for (int i = 0; i < lines.Count; i++)
            {
                string[] parts = lines[i].Split('|');

                if (parts[0] == id)
                {
                    parts[7] = "False";
                    parts[6] = DateTime.Now.ToString();

                    lines[i] = string.Join("|", parts);

                    found = true;
                    break;
                }
            }

            if (found)
            {
                File.WriteAllLines(recordFile, lines);
                Audit("SOFT DELETE", id);
                Console.WriteLine("Appointment cancelled.");
            }
            else
            {
                Console.WriteLine("Appointment not found.");
            }

            Pause();
        }

        static void HardDelete()
        {
            Console.Clear();

            Console.Write("Enter Record ID: ");
            string id = Console.ReadLine();

            List<string> lines = File.ReadAllLines(recordFile).ToList();

            int before = lines.Count;

            lines = lines.Where(x => !x.StartsWith(id + "|")).ToList();

            if (lines.Count < before)
            {
                File.WriteAllLines(recordFile, lines);
                Audit("HARD DELETE", id);
                Console.WriteLine("Record permanently deleted.");
            }
            else
            {
                Console.WriteLine("Record not found.");
            }

            Pause();
        }

        static void GenerateReport()
        {
            Console.Clear();

            string[] lines = File.ReadAllLines(recordFile);

            int active = 0;
            int inactive = 0;

            foreach (string line in lines)
            {
                string[] parts = line.Split('|');

                if (parts.Length >= 9)
                {
                    if (parts[7] == "True")
                        active++;
                    else
                        inactive++;
                }
            }

            Console.WriteLine("===== CLINIC REPORT =====");
            Console.WriteLine("Total Appointments : " + lines.Length);
            Console.WriteLine("Active Appointments: " + active);
            Console.WriteLine("Cancelled          : " + inactive);

            Audit("REPORT", "Generated clinic report");
            Pause();
        }

        static string GenerateId()
        {
            return "APP-" + DateTime.Now.Ticks;
        }

        static string GenerateChecksum(string input)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(
                    Encoding.UTF8.GetBytes(input));

                StringBuilder sb = new StringBuilder();

                foreach (byte b in bytes)
                    sb.Append(b.ToString("X2"));

                return sb.ToString();
            }
        }

        static void Audit(string action, string details)
        {
            File.AppendAllLines(auditFile,
                new[] { $"{DateTime.Now} | {action} | {details}" });
        }

        static void Display(string[] parts)
        {
            Console.WriteLine("--------------------------------");
            Console.WriteLine("Record ID        : " + parts[0]);
            Console.WriteLine("Patient Name     : " + parts[1]);
            Console.WriteLine("Doctor Name      : " + parts[2]);
            Console.WriteLine("Appointment Date : " + parts[3]);
            Console.WriteLine("Reason           : " + parts[4]);
            Console.WriteLine("Created At       : " + parts[5]);
            Console.WriteLine("Updated At       : " + parts[6]);
            Console.WriteLine("Active           : " + parts[7]);
            Console.WriteLine();
        }

        static void Pause()
        {
            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey();
        }
    }
}