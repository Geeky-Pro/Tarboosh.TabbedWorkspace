using System.Windows;
using System.Windows.Controls;

namespace TabbedWorkspace.ConsumerSample;

public sealed class DocumentContentTemplateSelector : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is DocumentTabViewModel document)
        {
            var resources = Application.Current.Resources;
            var key = document.Kind == "company-info"
                ? "CompanyInfoContentTemplate"
                : "DocumentContentTemplate";
            return resources[key] as DataTemplate;
        }

        return base.SelectTemplate(item, container);
    }
}
