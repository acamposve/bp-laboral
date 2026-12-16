import Tab from "@mui/material/Tab";
import MuiTabs from "@mui/material/Tabs";
import { useSearchParams } from "react-router";

/**
 * Standard submodule tab bar, synchronized with the URL via the `tab` search param so every tab
 * is deep-linkable and the browser back/forward buttons work. Pair it with
 * {@link SubmoduleTabPanel} passing the same `id` so each panel points at its tab with
 * `aria-labelledby` (WAI-ARIA tabs pattern).
 */
export function SubmoduleTabs({
  id,
  tabs,
  value,
  onChange,
  syncSearchParam = true,
}: {
  /** Stable id namespace shared with the paired {@link SubmoduleTabPanel}s. */
  id: string;
  /** Tab definitions; `id` is the search-param value, `label` the visible text. */
  tabs: ReadonlyArray<{ id: string; label: string; badge?: number }>;
  /** Currently active tab id (kept in sync with the URL by the page). */
  value: string;
  onChange: (tabId: string) => void;
  /** Disable query-string syncing when the parent maps tabs to distinct route paths. */
  syncSearchParam?: boolean;
}) {
  const [searchParams, setSearchParams] = useSearchParams();
  const activeIndex = Math.max(
    0,
    tabs.findIndex((tab) => tab.id === value),
  );

  function select(tabId: string) {
    if (syncSearchParam) {
      const next = new URLSearchParams(searchParams);
      next.set("tab", tabId);
      setSearchParams(next, { replace: false });
    }
    onChange(tabId);
  }

  return (
    <MuiTabs
      value={activeIndex}
      onChange={(_, newValue: number) => select(tabs[newValue]?.id ?? value)}
      aria-label="Submódulos de la página"
      id={id}
      variant="scrollable"
      allowScrollButtonsMobile
      sx={{ mb: 2, borderBottom: 1, borderColor: "divider" }}
    >
      {tabs.map((tab) => (
        <Tab
          key={tab.id}
          label={
            tab.badge !== undefined ? `${tab.label} (${tab.badge})` : tab.label
          }
          id={`${id}-tab-${tab.id}`}
          aria-controls={`${id}-panel-${tab.id}`}
        />
      ))}
    </MuiTabs>
  );
}

/** Accessible panel paired with {@link SubmoduleTabs}: carries `role="tabpanel"`. */
export function SubmoduleTabPanel({
  tabsId,
  tabId,
  activeTabId,
  keepMounted = false,
  children,
}: {
  /** Same id namespace given to the paired {@link SubmoduleTabs}. */
  tabsId: string;
  tabId: string;
  activeTabId: string;
  /** Keep inactive content mounted when switching tabs must preserve in-progress state. */
  keepMounted?: boolean;
  children: React.ReactNode;
}) {
  return (
    <div
      role="tabpanel"
      id={`${tabsId}-panel-${tabId}`}
      aria-labelledby={`${tabsId}-tab-${tabId}`}
      hidden={tabId !== activeTabId}
    >
      {tabId === activeTabId || keepMounted ? children : null}
    </div>
  );
}
