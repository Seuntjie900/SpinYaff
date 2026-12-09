-- 50-11: the full-text search of the database (BoardConfiguration:SearchProvider = Database). The posts without their
-- hidden content (hide, hide-reply, hide-reply-thanks, hide-thanks, hide-posts, group-hide: like the Lucene index)
-- and the subjects of the topics, with the text search configuration simple.
ALTER TABLE "{YafQ}Message" ADD COLUMN "SearchVector" tsvector
    GENERATED ALWAYS AS (to_tsvector('simple'::regconfig, regexp_replace(regexp_replace(regexp_replace(regexp_replace(regexp_replace(regexp_replace(coalesce("Message", ''), '\[hide-reply(=[^]]*)??\].*?\[/hide-reply\]', '', 'gi'), '\[hide-reply-thanks(=[^]]*)??\].*?\[/hide-reply-thanks\]', '', 'gi'), '\[group-hide(=[^]]*)??\].*?\[/group-hide\]', '', 'gi'), '\[hide(=[^]]*)??\].*?\[/hide\]', '', 'gi'), '\[hide-thanks(=[^]]*)??\].*?\[/hide-thanks\]', '', 'gi'), '\[hide-posts(=[^]]*)??\].*?\[/hide-posts\]', '', 'gi'))) STORED;

CREATE INDEX "IX_{YafQ}Message_SearchVector" ON "{YafQ}Message" USING GIN ("SearchVector");

ALTER TABLE "{YafQ}Topic" ADD COLUMN "SearchVector" tsvector
    GENERATED ALWAYS AS (to_tsvector('simple'::regconfig, coalesce("Topic", ''))) STORED;

CREATE INDEX "IX_{YafQ}Topic_SearchVector" ON "{YafQ}Topic" USING GIN ("SearchVector");
