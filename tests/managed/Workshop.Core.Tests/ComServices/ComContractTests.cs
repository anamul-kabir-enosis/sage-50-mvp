using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Workshop.ComServices;

namespace Workshop.Core.Tests.ComServices
{
    [TestFixture]
    [Category("Unit")]
    public class ComContractTests
    {
        // Contract guard: the IDL and the managed declarations describe one vtable.
        [Test]
        [Description("FR-018")]
        public void ManagedDeclarations_ComparedWithIdl_Match()
        {
            string idl = ReadIdl();
            var declaration = Regex.Match(idl,
                @"\[\s*object\s*,\s*uuid\(([0-9A-Fa-f\-]+)\)[^\]]*\]\s*interface\s+IWorkshopSessionStatus\s*:\s*IUnknown\s*\{(.*?)\}\s*;",
                RegexOptions.Singleline);
            var coclass = Regex.Match(idl, @"\[\s*uuid\(([0-9A-Fa-f\-]+)\)\s*\]\s*coclass\s+WorkshopSessionStatus\b");
            Assert.That(declaration.Success, Is.True, "the interface was not found in the IDL");
            Assert.That(coclass.Success, Is.True, "the coclass was not found in the IDL");

            var contract = typeof(IWorkshopSessionStatus);
            Assert.That(contract.GUID, Is.EqualTo(new Guid(declaration.Groups[1].Value)), "interface UUID");
            Assert.That(typeof(SessionStatusService).GUID, Is.EqualTo(new Guid(coclass.Groups[1].Value)), "coclass UUID");
            Assert.That(contract.GetCustomAttribute<InterfaceTypeAttribute>()?.Value,
                Is.EqualTo(ComInterfaceType.InterfaceIsIUnknown));

            var expected = Regex.Matches(declaration.Groups[2].Value, @"HRESULT\s+(\w+)\s*\((.*?)\)\s*;", RegexOptions.Singleline)
                .Cast<Match>()
                .Select(method => method.Groups[1].Value + "(" + string.Join(", ", method.Groups[2].Value.Split(',')
                    .Select(parameter => Regex.Replace(parameter.Trim(), @"\s+\w+$", string.Empty))) + ")")
                .ToArray();
            var actual = contract.GetMethods()
                .OrderBy(method => method.MetadataToken)
                .Select(Signature)
                .ToArray();

            Assert.That(expected, Has.Length.EqualTo(4), "methods of the IDL interface");
            Assert.That(actual, Is.EqualTo(expected), "method names, order and parameter types");
        }

        // The managed method written as the IDL writes it, for example "GetState([out] long*)".
        private static string Signature(MethodInfo method)
        {
            Assert.That(method.ReturnType, Is.EqualTo(typeof(void)), method.Name + " returns the HRESULT");
            Assert.That(method.GetMethodImplementationFlags() & MethodImplAttributes.PreserveSig,
                Is.EqualTo((MethodImplAttributes)0), method.Name + " keeps the COM signature translation");
            return method.Name + "(" + string.Join(", ", method.GetParameters().Select(IdlType)) + ")";
        }

        private static string IdlType(ParameterInfo parameter)
        {
            var marshal = parameter.GetCustomAttribute<MarshalAsAttribute>();
            string direction = parameter.IsOut ? "[out] " : "[in] ";
            var type = parameter.ParameterType;
            if (type == typeof(int).MakeByRefType() && marshal == null)
            {
                return direction + "long*";
            }
            if (type == typeof(string).MakeByRefType() && marshal?.Value == UnmanagedType.BStr)
            {
                return direction + "BSTR*";
            }
            if (type == typeof(string[]).MakeByRefType() && marshal?.Value == UnmanagedType.SafeArray
                && marshal.SafeArraySubType == VarEnum.VT_BSTR)
            {
                return direction + "SAFEARRAY(BSTR)*";
            }
            return "unexpected type " + type.Name;
        }

        private static string ReadIdl()
        {
            var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Workshop.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Workshop.sln was not found above the test folder");
            return File.ReadAllText(Path.Combine(directory.FullName,
                @"src\native\Workshop.Common\com\WorkshopSession.idl"));
        }
    }
}
