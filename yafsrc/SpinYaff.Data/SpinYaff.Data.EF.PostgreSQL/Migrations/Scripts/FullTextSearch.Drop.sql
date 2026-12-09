DROP INDEX "IX_{YafQ}Topic_SearchVector";

ALTER TABLE "{YafQ}Topic" DROP COLUMN "SearchVector";

DROP INDEX "IX_{YafQ}Message_SearchVector";

ALTER TABLE "{YafQ}Message" DROP COLUMN "SearchVector";
