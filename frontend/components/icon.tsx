export function Icon({ name }: { name: string }) {
  return <svg className="icon" aria-hidden="true"><use href={`/portal-icons.svg#i-${name}`} /></svg>;
}
