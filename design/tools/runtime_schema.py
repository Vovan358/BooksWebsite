"""Use the verified SQL dictionary to label the existing three diagram sheets."""
from pathlib import Path
import xml.etree.ElementTree as ET

def apply_schema(sheets):
    dictionary = Path(__file__).resolve().parents[1] / '14-runtime-data.md'
    fields = {}
    for line in dictionary.read_text(encoding="utf-8").splitlines():
        if line.startswith("## "):
            db = line[3:]
        if line.startswith("### "):
            table = line[4:]
            fields[db, table] = [table]
        if line.startswith("| "):
            if db not in ("IdentityDb", "StoreDb", "CommunityDb") or line.startswith("| Поле"):
                continue
            field, kind, nullable = (v.strip() for v in line.strip("|").split("|"))
            flags = []
            if field == "Id":
                flags += ["PK", "IDENTITY"]
            if field == "EventId" or table in ("CommentReports","CommentVotes","OrderItems","FavoriteBooks","BookStates","UserProfiles") and field in ("ReviewId","OrderId","BookId","UserId"):
                flags.append("PK")
            if field in ("ReviewId","OrderId") or field == "BookId" and table != "BookStates" or field == "UserId" and table == "UserProfiles":
                flags.append("FK")
            if field == "UserId" and table != "UserProfiles" or field == "BookId" and table != "OrderItems":
                flags.append("EXT")
            if field == "NormalizedUsername":
                flags.append("UK")
            if nullable == "Да":
                flags.append("NULL")
            fields[db,table].append(field + " : " + kind + ("  ["+" ".join(flags)+"]" if flags else ""))
    fields['StoreDb','Orders'].append("UK UserId, IdempotencyKey")
    fields['CommunityDb','Comments'].append("UK BookId, UserId")
    for sheet in sheets[:3]:
        db = sheet.get("name")
        for (owner,table), lines in fields.items():
            if owner == db:
                cell = sheet.find(f".//mxCell[@id='{table}']")
                assert cell is not None, table
                cell.set("value","\n".join(lines))
        sheet.find(".//mxCell[@id='note1']").set("value","Словарь работающего стенда — 14-runtime-data.md. В Body хранится JSON события с контекстом трассировки.")

if __name__ == "__main__":
    path = Path(__file__).resolve().parents[1] / 'diagrams/new draw io/databases.drawio'
    doc = ET.parse(path)
    apply_schema(doc.findall("diagram"))
    doc.write(path, encoding="utf-8", xml_declaration=True)
