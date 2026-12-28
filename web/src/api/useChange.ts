import { useMutation, useQueryClient, type QueryKey } from '@tanstack/react-query'

/** A change that reloads `affected` afterwards, also when it fails, because a failure can mean the page is out of date. */
export function useChange<Input, Output>(change: (input: Input) => Promise<Output>, affected: QueryKey, exact = false) {
  const queries = useQueryClient()
  return useMutation({
    mutationFn: change,
    onSettled: async () => {
      // A first load still under way would be reused as the reload, and it may predate the change.
      await queries.cancelQueries({ queryKey: affected, exact })
      await queries.invalidateQueries({ queryKey: affected, exact })
    },
  })
}
