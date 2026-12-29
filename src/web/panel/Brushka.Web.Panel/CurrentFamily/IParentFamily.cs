namespace Brushka.Web.Panel.CurrentFamily;

internal interface IParentFamily
{
    Task<ParentFamilyResult> Get(CancellationToken cancellationToken);

    void ReportChange();
}
