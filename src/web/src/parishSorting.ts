export function sortParishes<T extends { name: string }>(parishes: T[]): T[] {
  return [...parishes].sort((left, right) =>
    left.name.localeCompare(right.name, "fr", { sensitivity: "base" })
  );
}
