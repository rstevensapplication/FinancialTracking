using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace UserSetup
{
    //replacement for ssms or other interface

    internal class Program
    {
        // The file dialog needs an STA thread; [STAThread] is ignored on an async Main, so Main stays synchronous.
        [STAThread]
        static void Main()
        {
            //display title
            Console.WriteLine("FinancialTracking - User Setup");
            Console.WriteLine("==============================");
            Console.WriteLine();

            //prompt to point at db with an open file dialog
            Console.WriteLine("Select the database file (or type a new file name to create one)...");
            var dbPath = PromptForDatabase();
            if (dbPath == null)
            {
                Console.WriteLine("No database selected. Exiting.");
                return;
            }
            Console.WriteLine($"Database: {dbPath}");
            Console.WriteLine();

            RunAsync(dbPath).GetAwaiter().GetResult();
        }

        private static string? PromptForDatabase()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Select the FinancialTracking database",
                Filter = "SQLite database (*.db)|*.db|All files (*.*)|*.*",
                CheckFileExists = false, // allows naming a new file; migrations below create it
                RestoreDirectory = true,
            };
            return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        }

        private static async Task RunAsync(string dbPath)
        {
            //use IAuthHandler DI mapping
            await using var services = BuildServices(dbPath);

            // Make sure the schema exists and is current, whether the file is new or was created by an older API build.
            await using (var scope = services.CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<FinancialTrackingContext>().Database.MigrateAsync();

            //display menu - option 1: create new user; option 2: change password of user; option 3: quit
            while (true)
            {
                Console.WriteLine("1. Create new user");
                Console.WriteLine("2. Change password of user");
                Console.WriteLine("3. Quit");
                Console.Write("> ");
                var choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                // A fresh scope per action, so each gets its own DbContext.
                await using var scope = services.CreateAsyncScope();
                var authHandler = scope.ServiceProvider.GetRequiredService<IAuthHandler>();
                switch (choice)
                {
                    case "1":
                        await CreateUserAsync(authHandler);
                        break;
                    case "2":
                        await ChangePasswordAsync(authHandler);
                        break;
                    case "3":
                    case null: // end of input
                        return;
                    default:
                        Console.WriteLine("Please enter 1, 2 or 3.");
                        break;
                }
                Console.WriteLine();
            }
        }

        private static ServiceProvider BuildServices(string dbPath)
        {
            var services = new ServiceCollection();
            services.AddLogging(); // no providers: AuthHandler's warnings aren't needed here
            services.AddDbContext<FinancialTrackingContext>(options => options.UseSqlite($"Data Source={dbPath}"));
            services.AddScoped<IFinancialTrackingContext>(sp => sp.GetRequiredService<FinancialTrackingContext>());
            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
            services.AddScoped<IAuthHandler, AuthHandler>();
            return services.BuildServiceProvider();
        }

        private static async Task CreateUserAsync(IAuthHandler authHandler)
        {
            var username = PromptUsername();
            if (username == null) return;

            if (await authHandler.GetAsync(username, CancellationToken.None) != null)
            {
                Console.WriteLine($"User '{username}' already exists. Use option 2 to change their password.");
                return;
            }

            var password = PromptNewPassword();
            if (password == null) return;

            try
            {
                await authHandler.AddAsync(username, password, CancellationToken.None);
                Console.WriteLine($"User '{username}' created.");
            }
            catch (DbUpdateException)
            {
                Console.WriteLine($"Unable to create user '{username}'; the name may already be taken.");
            }
        }

        private static async Task ChangePasswordAsync(IAuthHandler authHandler)
        {
            var username = PromptUsername();
            if (username == null) return;

            var user = await authHandler.GetAsync(username, CancellationToken.None);
            if (user == null)
            {
                Console.WriteLine($"User '{username}' not found.");
                return;
            }
            if (!user.IsActive)
                Console.WriteLine($"Note: user '{username}' is inactive, so they still won't be able to log in.");

            var password = PromptNewPassword();
            if (password == null) return;

            await authHandler.UpdatePasswordAsync(user.Id, password, CancellationToken.None);
            Console.WriteLine($"Password changed for '{username}'.");
        }

        private static string? PromptUsername()
        {
            Console.Write("Username: ");
            var username = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(username))
            {
                Console.WriteLine("Username is required.");
                return null;
            }
            return username;
        }

        /// <summary>Asks for the password twice; returns null if it is empty or the two don't match.</summary>
        private static string? PromptNewPassword()
        {
            var password = ReadMasked("Password: ");
            if (string.IsNullOrEmpty(password))
            {
                Console.WriteLine("Password is required.");
                return null;
            }
            if (ReadMasked("Confirm password: ") != password)
            {
                Console.WriteLine("Passwords don't match.");
                return null;
            }
            return password;
        }

        /// <summary>Reads a line without echoing it, showing '*' per character.</summary>
        private static string ReadMasked(string prompt)
        {
            Console.Write(prompt);
            var input = new StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                    break;
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (input.Length > 0)
                    {
                        input.Length--;
                        Console.Write("\b \b");
                    }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    input.Append(key.KeyChar);
                    Console.Write('*');
                }
            }
            Console.WriteLine();
            return input.ToString();
        }
    }
}
