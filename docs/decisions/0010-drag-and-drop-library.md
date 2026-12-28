# 0010: Drag tasks with dnd-kit

Status: Accepted, 2026-12-28

## Context

People drag tasks within and between columns, with a mouse or a finger (FR-11). A tap must still open a card and a swipe must still scroll. The same move must be possible without dragging.

Production sends the Content-Security-Policy `default-src 'self'`. It blocks `<style>` tags that a script adds to the page.

## Options

- **The browser's own drag and drop:** no dependency, but support for touch is uneven across phones.
- **`@hello-pangea/dnd` 18:** made for boards, with keyboard dragging. It adds `<style>` tags, so the policy would have to be weaker.
- **`@dnd-kit/react` 0.5:** the newer dnd-kit. It also adds `<style>` tags, and it is not yet at version 1.
- **`@dnd-kit/core` 6:** the established dnd-kit. It adds no `<style>` tags. Its last release was in December 2024.

## Decision

Use `@dnd-kit/core` 6 for dragging with a mouse or finger. Leave out its companion `@dnd-kit/sortable`, which moves the other cards aside during a drag. A line shows where the card will land instead. The code that finds that place is about 15 lines, and its answer, "after this card, in this column", is what the API expects.

Moving without dragging is a form on the task page, with a list of columns and a list of places. It uses the same endpoint.

## Consequences

- The Content-Security-Policy stays strict.
- The form works for keyboard, screen reader and voice users, and for anyone who finds dragging hard. It takes more steps than dragging.
- The library may get no more updates. Only `DragArea.tsx` and `BoardPage.tsx` use it, so replacing it would not affect the rest of the app.
