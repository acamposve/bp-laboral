import { useState } from "react";
import type { ReactNode } from "react";

import {
  AccountCircleOutlined,
  AccountTreeOutlined,
  AssignmentOutlined,
  BarChartOutlined,
  BusinessOutlined,
  CardGiftcardOutlined,
  CategoryOutlined,
  DashboardOutlined,
  DescriptionOutlined,
  FactCheckOutlined,
  LoginOutlined,
  LogoutOutlined,
  ManageAccountsOutlined,
  Menu as MenuIcon,
  PaymentsOutlined,
  PrivacyTipOutlined,
  ShowChartOutlined,
  StorageOutlined,
  TuneOutlined,
  UploadFileOutlined,
} from "@mui/icons-material";
import AppBar from "@mui/material/AppBar";
import Box from "@mui/material/Box";
import Breadcrumbs from "@mui/material/Breadcrumbs";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import Drawer from "@mui/material/Drawer";
import IconButton from "@mui/material/IconButton";
import List from "@mui/material/List";
import ListItem from "@mui/material/ListItem";
import ListItemButton from "@mui/material/ListItemButton";
import ListItemIcon from "@mui/material/ListItemIcon";
import ListItemText from "@mui/material/ListItemText";
import ListSubheader from "@mui/material/ListSubheader";
import Link from "@mui/material/Link";
import Toolbar from "@mui/material/Toolbar";
import Typography from "@mui/material/Typography";
import { Link as RouterLink, Outlet, useLocation } from "react-router";

import { pastelTokens } from "../theme/pastelTheme";
import { useSession } from "../session/SessionContext";

type NavItem = { to: string; label: string; icon: ReactNode };

const workItems: NavItem[] = [
  { to: "/panel", label: "Panel", icon: <DashboardOutlined /> },
  { to: "/estructura", label: "Estructura", icon: <AccountTreeOutlined /> },
  { to: "/valoracion", label: "Valoración", icon: <FactCheckOutlined /> },
  { to: "/bandas", label: "Bandas", icon: <ShowChartOutlined /> },
  { to: "/resultados", label: "Resultados", icon: <BarChartOutlined /> },
  { to: "/operaciones", label: "Operaciones", icon: <PaymentsOutlined /> },
  { to: "/beneficios", label: "Beneficios", icon: <CardGiftcardOutlined /> },
  { to: "/desempeno", label: "Desempeño", icon: <AssignmentOutlined /> },
];

const organizationItems: NavItem[] = [
  { to: "/empresa", label: "Empresa", icon: <BusinessOutlined /> },
  { to: "/administracion", label: "Administración", icon: <ManageAccountsOutlined /> },
  { to: "/catalogos", label: "Catálogos", icon: <CategoryOutlined /> },
  { to: "/documentos", label: "Documentos", icon: <DescriptionOutlined /> },
  { to: "/importaciones", label: "Importaciones", icon: <UploadFileOutlined /> },
];

const accountItems: NavItem[] = [
  { to: "/tenant", label: "Contexto", icon: <TuneOutlined /> },
  { to: "/cuenta", label: "Mi cuenta", icon: <AccountCircleOutlined /> },
  { to: "/privacidad", label: "Privacidad", icon: <PrivacyTipOutlined /> },
];

const routeLabels: Record<string, string> = {
  "/": "Panel",
  "/panel": "Panel",
  "/sesion": "Iniciar sesión",
  "/registro": "Crear cuenta de prueba",
  "/tenant": "Contexto de empresa",
  "/estructura": "Estructura organizacional",
  "/valoracion": "Cargos y valoración",
  "/bandas": "Bandas salariales",
  "/resultados": "Resultados de compensación",
  "/operaciones": "Periodos, nómina, beneficios y desempeño",
  "/beneficios": "Beneficios",
  "/desempeno": "Desempeño",
  "/cuenta": "Mi cuenta",
  "/empresa": "Empresa",
  "/administracion": "Administración de usuarios",
  "/catalogos": "Catálogos y contenido",
  "/catalogos/enlaces": "Enlaces de interés",
  "/catalogos/glosario": "Glosario",
  "/empresa/onboarding": "Configuración inicial de la empresa",
  "/importaciones": "Importaciones",
  "/documentos": "Documentos",
  "/referencia": "Datos de referencia",
  "/acceso-denegado": "Acceso denegado",
  "/privacidad": "Privacidad y tratamiento de datos",
};

const drawerWidth = 260;

function isActivePath(pathname: string, to: string): boolean {
  if (to === "/panel") return pathname === "/" || pathname === "/panel";
  return pathname === to;
}

function NavGroup({
  title,
  items,
  pathname,
}: {
  title: string;
  items: NavItem[];
  pathname: string;
}) {
  if (items.length === 0) return null;
  return (
    <>
      <ListSubheader disableSticky>{title}</ListSubheader>
      {items.map((item) => {
        const active = isActivePath(pathname, item.to);
        return (
          <ListItem key={item.to} disablePadding>
            <ListItemButton
              component={RouterLink}
              to={item.to}
              selected={active}
              aria-current={active ? "page" : undefined}
            >
              <ListItemIcon>{item.icon}</ListItemIcon>
              <ListItemText primary={item.label} />
            </ListItemButton>
          </ListItem>
        );
      })}
    </>
  );
}

function DrawerContent({ pathname }: { pathname: string }) {
  const { session } = useSession();
  const visibleAccountItems = session
    ? accountItems
    : accountItems.filter((item) => item.to === "/privacidad");

  return (
    <Box component="nav" aria-label="Navegación principal" sx={{ overflowY: "auto", flexGrow: 1 }}>
      <Box sx={{ display: "flex", alignItems: "center", gap: 1, px: 2, py: 2.25 }}>
        <Box
          aria-hidden="true"
          sx={{
            width: 38,
            height: 38,
            borderRadius: 2,
            display: "grid",
            placeItems: "center",
            bgcolor: pastelTokens.primaryPastel,
            color: pastelTokens.primaryDark,
            fontWeight: 700,
            letterSpacing: "-0.02em",
          }}
        >
          BP
        </Box>
        <Box>
          <Typography component="span" sx={{ display: "block", fontWeight: 700, lineHeight: 1.2 }}>
            BPlaboral
          </Typography>
          <Typography component="span" variant="caption" color="text.secondary">
            Mesa de trabajo
          </Typography>
        </Box>
      </Box>
      <List disablePadding>
        {session ? (
          <>
            <NavGroup title="Trabajo" items={workItems} pathname={pathname} />
            <NavGroup title="Organización" items={organizationItems} pathname={pathname} />
            <NavGroup title="Cuenta" items={visibleAccountItems} pathname={pathname} />
            {session.tenant.isPlatformAdmin ? (
              <NavGroup
                title="Plataforma"
                items={[
                  {
                    to: "/referencia",
                    label: "Referencia",
                    icon: <StorageOutlined />,
                  },
                ]}
                pathname={pathname}
              />
            ) : null}
          </>
        ) : (
          <NavGroup
            title="Acceso"
            items={[
              { to: "/panel", label: "Panel", icon: <DashboardOutlined /> },
              ...visibleAccountItems,
            ]}
            pathname={pathname}
          />
        )}
      </List>
    </Box>
  );
}

/**
 * MUI workbench shell (A-006). The anonymous state keeps the navigation deliberately short:
 * the dashboard, the privacy note and the sign-in action are the only useful destinations before
 * a session exists. Once authenticated, the drawer groups the day-to-day work, the organization
 * administration, the account and (for platform administrators) the reference catalog.
 */
export function AppShell() {
  const { session, signOut } = useSession();
  const location = useLocation();
  const [mobileOpen, setMobileOpen] = useState(false);

  const currentLabel =
    routeLabels[location.pathname] ??
    (location.pathname === "/panel" ? "Panel" : "Página no encontrada");
  const isHome = location.pathname === "/" || location.pathname === "/panel";
  const tenantLabel = session ? `Tenant ${session.tenant.tenantId ?? "—"}` : "";

  return (
    <Box sx={{ display: "flex", minHeight: "100vh", bgcolor: "background.default" }}>
      <Box
        component="a"
        href="#contenido"
        sx={{
          position: "absolute",
          left: -9999,
          top: 8,
          zIndex: 2000,
          px: 2,
          py: 1,
          borderRadius: 2,
          bgcolor: "primary.main",
          color: "primary.contrastText",
          textDecoration: "none",
          "&:focus": { left: 16 },
        }}
      >
        Saltar al contenido principal
      </Box>

      <AppBar
        position="fixed"
        sx={{
          zIndex: (theme) => theme.zIndex.drawer + 1,
          width: { md: `calc(100% - ${drawerWidth}px)` },
          ml: { md: `${drawerWidth}px` },
        }}
      >
        <Toolbar>
          <IconButton
            aria-label="Abrir navegación"
            color="inherit"
            onClick={() => setMobileOpen(true)}
            sx={{ display: { xs: "inline-flex", md: "none" }, mr: 1 }}
          >
            <MenuIcon />
          </IconButton>
          <Box
            component={RouterLink}
            to="/panel"
            sx={{
              display: { xs: "flex", md: "none" },
              alignItems: "center",
              gap: 1,
              textDecoration: "none",
              color: "inherit",
              mr: 2,
            }}
          >
            <Box
              aria-hidden="true"
              sx={{
                width: 32,
                height: 32,
                borderRadius: 1.5,
                display: "grid",
                placeItems: "center",
                bgcolor: pastelTokens.primaryPastel,
                color: pastelTokens.primaryDark,
                fontWeight: 700,
              }}
            >
              BP
            </Box>
            <Typography
              component="span"
              sx={{ fontWeight: 700, display: { xs: "none", sm: "block" } }}
            >
              BPlaboral
            </Typography>
          </Box>
          <Box sx={{ flexGrow: 1 }} />
          {session ? (
            <>
              <Chip
                label={tenantLabel}
                color={
                  session.tenant.isReference || session.tenant.isReadOnly ? "warning" : "primary"
                }
                size="small"
                sx={{ mr: 1 }}
              />
              <Button
                color="inherit"
                variant="text"
                size="small"
                startIcon={<LogoutOutlined />}
                onClick={() => void signOut()}
              >
                Cerrar sesión
              </Button>
            </>
          ) : (
            <Button
              component={RouterLink}
              to="/sesion"
              variant="contained"
              size="small"
              startIcon={<LoginOutlined />}
            >
              Iniciar sesión
            </Button>
          )}
        </Toolbar>
      </AppBar>

      <Drawer
        variant="permanent"
        sx={{
          display: { xs: "none", md: "block" },
          width: drawerWidth,
          flexShrink: 0,
          "& .MuiDrawer-paper": {
            width: drawerWidth,
            boxSizing: "border-box",
            display: "flex",
            flexDirection: "column",
          },
        }}
      >
        <DrawerContent pathname={location.pathname} />
      </Drawer>

      {mobileOpen ? (
        <Drawer
          variant="temporary"
          open
          onClose={() => setMobileOpen(false)}
          ModalProps={{ keepMounted: false }}
          sx={{
            display: { xs: "block", md: "none" },
            "& .MuiDrawer-paper": {
              width: drawerWidth,
              boxSizing: "border-box",
              display: "flex",
              flexDirection: "column",
            },
          }}
        >
          <DrawerContent pathname={location.pathname} />
        </Drawer>
      ) : null}

      <Box
        component="main"
        id="contenido"
        tabIndex={-1}
        sx={{
          flexGrow: 1,
          minWidth: 0,
          ml: { md: `${drawerWidth}px` },
          p: { xs: 2, sm: 3 },
          display: "flex",
          flexDirection: "column",
          minHeight: "100vh",
        }}
      >
        <Toolbar />
        <Breadcrumbs aria-label="Ruta de navegación" sx={{ mb: { xs: 1.5, sm: 2 } }}>
          {isHome ? (
            <Typography variant="body2" color="text.secondary">
              Inicio
            </Typography>
          ) : (
            <Link
              component={RouterLink}
              to="/panel"
              color="inherit"
              underline="hover"
              variant="body2"
            >
              Inicio
            </Link>
          )}
          <Typography variant="body2" color="text.primary" aria-current="page">
            {currentLabel}
          </Typography>
        </Breadcrumbs>
        <Box sx={{ flexGrow: 1 }}>
          <Outlet />
        </Box>
        <Box component="footer" sx={{ pt: 3, mt: 2, borderTop: 1, borderColor: "divider" }}>
          <Typography variant="caption" color="text.secondary">
            BPlaboral — entorno de trabajo. Datos exclusivamente sintéticos.
          </Typography>
        </Box>
      </Box>
    </Box>
  );
}
