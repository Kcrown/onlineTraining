import { Card, CardContent, Typography } from "@mui/material";

export default function PortalPlaceholder({ title, detail }: { title: string; detail: string }) { return <Card><CardContent sx={{ py: 7 }}><Typography variant="overline" color="primary.main">Next.js migration</Typography><Typography variant="h4" component="h1" gutterBottom>{title}</Typography><Typography color="text.secondary">{detail}</Typography></CardContent></Card>; }
