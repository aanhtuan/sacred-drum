-- Map 0 is the complete journey. Map 1..3 record deltas since the last exit.
create table public.game_results (
    player_id uuid not null references auth.users(id) on delete cascade,
    result_id uuid not null,
    map_id smallint not null check (map_id between 0 and 3),
    player_name text not null check (length(btrim(player_name)) between 1 and 16
                                     and player_name !~ '[[:cntrl:]<>]'),
    score integer not null check (score between 0 and 10000000),
    seconds real not null check (seconds > 0 and seconds < 31536000),
    gold integer not null check (gold between 0 and 10000000),
    gold_collected integer not null check (gold_collected between 0 and 10000000),
    kills integer not null check (kills between 0 and 1000000),
    bosses integer not null check (bosses between 0 and 10000),
    deaths integer not null check (deaths between 0 and 1000000),
    created_at timestamptz not null default now(),
    primary key (player_id, result_id, map_id)
);
create index game_results_top on public.game_results
    (map_id, player_id, score desc, deaths, seconds, created_at);
create index game_results_recent on public.game_results (player_id, created_at desc);
alter table public.game_results enable row level security;
revoke all on public.game_results from public, anon, authenticated;

create function public.sd_submit(entry jsonb) returns void
language sql security definer set search_path = '' as $$
    insert into public.game_results
        (player_id,result_id,map_id,player_name,score,seconds,gold,gold_collected,kills,bosses,deaths)
    values (auth.uid(), (entry->>'id')::uuid, (entry->>'map')::smallint, btrim(entry->>'playerName'),
        (entry->>'score')::integer, (entry->>'seconds')::real, (entry->>'gold')::integer,
        (entry->>'goldCollected')::integer, (entry->>'kills')::integer,
        (entry->>'bosses')::integer, (entry->>'deaths')::integer)
    on conflict (player_id,result_id,map_id) do nothing;
$$;

-- -1 = last ten personal journeys; otherwise best result per player.
create function public.sd_board(stage integer)
returns table ("playerName" text, score integer, seconds real, gold integer,
               "goldCollected" integer, kills integer, bosses integer, deaths integer)
language sql stable security definer set search_path = '' as $$
    with ranked as (
        select r.*, row_number() over (partition by r.player_id
            order by r.score desc,r.deaths,r.seconds,r.created_at,r.result_id) as place
        from public.game_results r
        where r.map_id = greatest(stage,0) and stage between -1 and 3
            and (stage <> -1 or r.player_id = auth.uid())
    )
    select player_name,score,seconds,gold,gold_collected,kills,bosses,deaths
    from ranked where stage = -1 or place = 1
    order by case when stage = -1 then created_at end desc,
        score desc,deaths,seconds,created_at,player_id
    limit 10;
$$;
revoke all on function public.sd_submit(jsonb), public.sd_board(integer) from public, anon, authenticated;
grant execute on function public.sd_submit(jsonb), public.sd_board(integer) to authenticated;
