#if defined _l4d2_shared_queue_included_
	#endinput
#endif
#define _l4d2_shared_queue_included_

/**
 * Gives the players of this server who wait for a place, in the order that !fila shows them.
 * The players who started the game are not in it, and it is empty while the server is kept
 * for a championship game, when the queue is off.
 *
 * @param clients	Array that receives the client indexes, the first of the queue at the start
 * @param size		Size of the array
 * @return			How many players were written in the array
 */
native int L4D2Queue_GetPlayers(int[] clients, int size);

public SharedPlugin __pl_l4d2_shared_queue =
{
	name = "l4d2_shared_queue",
	file = "l4d2_shared_queue.smx",
#if defined REQUIRE_PLUGIN
	required = 1,
#else
	required = 0,
#endif
};

#if !defined REQUIRE_PLUGIN
public void __pl_l4d2_shared_queue_SetNTVOptional()
{
	MarkNativeAsOptional("L4D2Queue_GetPlayers");
}
#endif
