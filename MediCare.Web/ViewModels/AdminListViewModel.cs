namespace MediCare.Web.ViewModels;

public record AdminAction(string Label, string Op, int Id, bool Reason = false, string Style = "");
public record AdminRow(string[] Cells, List<AdminAction> Actions);
public record AdminListViewModel(string Title, string[] Headers, List<AdminRow> Rows);