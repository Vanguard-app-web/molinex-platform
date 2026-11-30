namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
public class RiceMill:AuditableAggregateRoot {
 public long Id {get;private set;} public string Name{get;private set;}=""; public string Location{get;private set;}="";
 private RiceMill(){}
 public RiceMill(long id,string name,string location){Guard.Against(id<=0||string.IsNullOrWhiteSpace(name)||name.Length>150||string.IsNullOrWhiteSpace(location)||location.Length>200,Error.Validation("INVALID_MILL","Name and location are required."));Id=id;Name=name.Trim();Location=location.Trim();}
}
