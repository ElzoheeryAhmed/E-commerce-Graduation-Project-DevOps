output "alb_urls" {
  value = [
    for port in keys(var.routes) :
    "${lower(var.alb_listen_protocol)}://${aws_lb.alb.dns_name}:${port}"
  ]
}