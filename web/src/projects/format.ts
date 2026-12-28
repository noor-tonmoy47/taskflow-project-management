const day = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })

/** A calendar date such as 2027-01-15, which has no time zone, as people write it. */
export const formatDate = (date: string) => day.format(new Date(date))
