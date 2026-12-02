import { NavLink } from 'react-router';

export interface NavItem {
  to: string;
  label: string;
}

/**
 * Navegación en píldoras. La activa en lima con texto oscuro (aria-current="page" lo pone NavLink);
 * las demás con borde. En móvil, si no caben, se desplazan en horizontal sin romper la página.
 */
export function NavPills({ items, label }: { items: NavItem[]; label: string }) {
  return (
    <nav aria-label={label} className="sui-scroll-x -mx-1 px-1">
      <ul className="flex w-max gap-2 py-1">
        {items.map((item) => (
          <li key={item.to}>
            <NavLink
              to={item.to}
              end
              className={({ isActive }) =>
                `sui-focus inline-flex h-10 items-center whitespace-nowrap rounded-full px-4 text-sm font-medium transition-colors duration-200 ${
                  isActive
                    ? 'bg-sui-lime-300 text-sui-black'
                    : 'border border-sui-moss-700 text-sui-text-muted hover:border-sui-moss-600 hover:text-sui-text'
                }`
              }
            >
              {item.label}
            </NavLink>
          </li>
        ))}
      </ul>
    </nav>
  );
}
