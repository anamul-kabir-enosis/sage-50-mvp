using System;
using System.Linq;
using FlaUI.Core.AutomationElements;
using NUnit.Framework;

namespace Workshop.Acceptance.Shell
{
    [TestFixture]
    [Category("UI")]
    public class ShellMenuTests
    {
        private static readonly string[][] Menus =
        {
            new[] { "Company", "Create", "Open", "Close", "Switch", "Session status", "Exit" },
            new[] { "Maintain", "Customers", "Vendors", "Stock items" },
            new[] { "Tasks", "New sales invoice" },
            new[] { "Lists", "Sales invoices" },
        };

        [Test]
        [Description("US5-AC1")]
        public void ShellMenu_TopLevelMenusOpened_ListEveryMvpCommand()
        {
            using (var host = ShellTestHost.Start())
            {
                var window = host.TryGetMainWindow(TimeSpan.FromSeconds(10));
                Assert.That(window, Is.Not.Null, "RED: the shell main window did not appear");

                foreach (var menu in Menus)
                {
                    var top = window.FindFirstDescendant(cf => cf.ByName(menu[0]));
                    Assert.That(top, Is.Not.Null, "top-level menu " + menu[0]);
                    top.Click();

                    foreach (var command in menu.Skip(1))
                    {
                        var item = window.Automation.GetDesktop().FindFirstDescendant(cf => cf.ByName(command));
                        Assert.That(item, Is.Not.Null, menu[0] + " > " + command);
                    }
                    FlaUI.Core.Input.Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.ESCAPE);
                }
            }
        }

        [Test]
        [Description("US5-AC2")]
        public void ShellMenu_SessionNotReady_DisablesEveryCommandExceptExit()
        {
            using (var host = ShellTestHost.Start())
            {
                var window = host.TryGetMainWindow(TimeSpan.FromSeconds(10));
                Assert.That(window, Is.Not.Null, "RED: the shell main window did not appear");

                foreach (var menu in Menus)
                {
                    var top = window.FindFirstDescendant(cf => cf.ByName(menu[0]));
                    Assert.That(top, Is.Not.Null, "top-level menu " + menu[0]);
                    top.Click();

                    foreach (var command in menu.Skip(1))
                    {
                        var item = window.Automation.GetDesktop().FindFirstDescendant(cf => cf.ByName(command));
                        Assert.That(item, Is.Not.Null, menu[0] + " > " + command);
                        bool expected = command == "Exit";
                        Assert.That(item.IsEnabled, Is.EqualTo(expected), menu[0] + " > " + command + " enabled state");
                    }
                    FlaUI.Core.Input.Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.ESCAPE);
                }
            }
        }
    }
}
