using MudBlazor;

namespace Marilog.Shared.UI.Pages.DocumentGroups
{
    // How a group's net balance reads on screen: + they owe us, − we owe, 0 settled.
    public static class DocumentGroupDisplay
    {
        public static (string Text, Color Color) Net(decimal net, string currencyCode) => net switch
        {
            > 0 => ($"They owe us {net:N2} {currencyCode}", Color.Success),
            < 0 => ($"We owe {-net:N2} {currencyCode}", Color.Error),
            _ => ("Settled", Color.Default)
        };
    }
}